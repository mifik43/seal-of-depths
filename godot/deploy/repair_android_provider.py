#!/usr/bin/env python3
"""Repair Godot 4.8 non-Gradle export's duplicate Android provider authority.

Input is a fresh export. Output is deliberately UNSIGNED and must be zipaligned
and signed by the established release key. Only the manifest string pool and
the AndroidX Startup provider authority are modified. All other ZIP members
are copied byte-for-byte before re-alignment. It is not a general APK editor.
"""
from __future__ import annotations

import argparse
from pathlib import Path
import struct
import zipfile

PACKAGE = "org.sealofdepths.game.preview10"
FILE_PROVIDER = "androidx.core.content.FileProvider"
START_PROVIDER = "androidx.startup.InitializationProvider"
ANDROID_NS = "http://schemas.android.com/apk/res/android"
U32 = struct.Struct("<I")
CHUNK = struct.Struct("<HHI")
POOL = struct.Struct("<HHI5I")
ATTR = struct.Struct("<IIIHBBI")
NO_INDEX = 0xFFFFFFFF
START_ELEMENT = 0x102
STRING = 3


def read_strings(pool: bytes):
    t, header, size, count, styles, flags, start, style_start = POOL.unpack_from(pool)
    if (t, header, size, styles, flags, style_start) != (1, 28, len(pool), 0, 0, 0):
        raise ValueError("Unexpected Android manifest string pool encoding")
    if start != header + 4 * count:
        raise ValueError("Unexpected Android manifest string pool offset")
    strings = []
    for i in range(count):
        pos = start + U32.unpack_from(pool, header + i * 4)[0]
        if pos + 2 > len(pool):
            raise ValueError("String outside pool")
        length = struct.unpack_from("<H", pool, pos)[0]
        if length >= 32768 or pos + 4 + length * 2 > len(pool):
            raise ValueError("Unsupported Android manifest string")
        raw = pool[pos+2:pos+2+length*2]
        if pool[pos+2+length*2:pos+4+length*2] != b"\x00\x00":
            raise ValueError("Unterminated Android manifest string")
        strings.append(raw.decode("utf-16le", errors="strict"))
    return strings


def write_strings(strings: list[str]) -> bytes:
    offsets = []
    raw = bytearray()
    for val in strings:
        encoded = val.encode("utf-16le")
        if len(encoded)//2 >= 32768:
            raise ValueError("Unsupported Android manifest string")
        offsets.append(len(raw))
        raw += struct.pack("<H", len(encoded)//2) + encoded + b"\x00\x00"
    raw += b"\x00" * (-len(raw) % 4)
    start = 28 + 4 * len(strings)
    return (POOL.pack(1, 28, start + len(raw), len(strings), 0, 0, start, 0)
            + b"".join(U32.pack(o) for o in offsets) + raw)


def repair_manifest(binary: bytes) -> tuple[bytes, bool]:
    if len(binary) < 36 or CHUNK.unpack_from(binary) != (3, 8, len(binary)):
        raise ValueError("Not a binary Android XML manifest")
    _, _, pool_size = CHUNK.unpack_from(binary, 8)
    if 8 + pool_size > len(binary):
        raise ValueError("Truncated Android manifest")
    strings = read_strings(binary[8:8+pool_size])
    rest = bytearray(binary[8+pool_size:])
    def s(i: int):
        if i == NO_INDEX:
            return None
        if not 0 <= i < len(strings):
            raise ValueError("Invalid Android manifest string reference")
        return strings[i]

    pos = 0
    providers = {}
    manifest_package = None
    while pos < len(rest):
        kind, head, size = CHUNK.unpack_from(rest, pos)
        if size < head or head < 8 or pos + size > len(rest):
            raise ValueError("Unexpected Android XML chunk")
        if kind == START_ELEMENT:
            if head != 16 or size < 36:
                raise ValueError("Malformed Android XML start element")
            _, name, attr_start, attr_size, attr_count, *_ = struct.unpack_from("<II6H", rest, pos + head)
            if attr_size != 20 or pos + head + attr_start + attr_count * attr_size > pos + size:
                raise ValueError("Malformed Android XML attributes")
            attrs = {}
            for i in range(attr_count):
                off = pos + head + attr_start + i * attr_size
                ns, key, raw, vsize, zero, typ, val = ATTR.unpack_from(rest, off)
                if vsize != 8 or zero:
                    raise ValueError("Malformed Android XML attribute")
                attrs[s(ns), s(key)] = (off, s(val) if typ == STRING else val, raw, typ)
            if s(name) == "manifest":
                manifest_package = attrs.get((None, "package"), (None, None))[1]
            if s(name) == "provider":
                provider = attrs.get((ANDROID_NS, "name"), (None, None))[1]
                auth = attrs.get((ANDROID_NS, "authorities"))
                exported = attrs.get((ANDROID_NS, "exported"))
                if not provider or auth is None or provider in providers:
                    raise ValueError("Unexpected provider definition")
                if exported is None or exported[1] != 0:
                    raise ValueError("Refusing exported Android provider")
                providers[provider] = auth
        pos += size

    if manifest_package != PACKAGE or set(providers) != {FILE_PROVIDER, START_PROVIDER}:
        raise ValueError("Unrecognized APK package or provider set")
    desired_file = PACKAGE + ".fileprovider"
    desired_start = PACKAGE + ".androidx-startup"
    file = providers[FILE_PROVIDER]
    startup = providers[START_PROVIDER]
    if file[1] != desired_file or file[3] != STRING or startup[3] != STRING:
        raise ValueError("Unexpected FileProvider authority")
    if startup[1] == desired_start:
        return binary, False
    if startup[1] != desired_file:
        raise ValueError("Unexpected AndroidX Startup authority")
    if desired_start not in strings:
        strings.append(desired_start)
    idx = strings.index(desired_start)
    # Both rawValue and the typed-data string index are updated; resource
    # name indices and all other XML chunks retain their original ordering.
    off = startup[0]
    struct.pack_into("<I", rest, off + 8, idx)
    struct.pack_into("<I", rest, off + 16, idx)
    pool = write_strings(strings)
    repaired = CHUNK.pack(3, 8, 8 + len(pool) + len(rest)) + pool + rest
    if repair_manifest(repaired)[1]:
        raise ValueError("Provider repair verification failed")
    return repaired, True


def repair_apk(source: Path, destination: Path) -> bool:
    if destination.exists() or source.resolve() == destination.resolve():
        raise ValueError("Choose a new output file; original export is preserved")
    with zipfile.ZipFile(source) as src:
        names = src.namelist()
        if len(names) != len(set(names)) or "AndroidManifest.xml" not in names:
            raise ValueError("Duplicate or missing APK ZIP members")
        repaired, changed = repair_manifest(src.read("AndroidManifest.xml"))
        try:
            with zipfile.ZipFile(destination, "w", allowZip64=False) as dst:
                for entry in src.infolist():
                    name = entry.filename
                    # Strip only conventional APK v1 signer files; v2/v3
                    # signature blocks are omitted by the ZIP rebuild.
                    if name.upper().startswith("META-INF/") and (
                        name.upper() == "META-INF/MANIFEST.MF" or name.upper().endswith((".SF", ".RSA", ".DSA", ".EC"))
                    ):
                        continue
                    dst.writestr(entry, repaired if name == "AndroidManifest.xml" else src.read(entry))
        except BaseException:
            destination.unlink(missing_ok=True)
            raise
    print("Provider authority repaired." if changed else "Provider authorities already distinct.")
    print("UNSIGNED output; zipalign and release-sign before publication:", destination)
    return changed


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    repair_apk(args.source, args.output)


if __name__ == "__main__":
    main()
