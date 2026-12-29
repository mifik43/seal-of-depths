"""Reject partial/mislabelled native Unity APK or WebGL player artifacts."""
import sys
import zipfile
from pathlib import Path

root = Path(__file__).resolve().parents[1] / "Builds"
target = sys.argv[1]
if target == "Android":
    path = Path(sys.argv[2]) if len(sys.argv) > 2 else root / "SealOfDepths-Unity-demo.apk"
    assert not path.is_symlink(), "unexpected APK symlink"
    assert path.is_file() and path.stat().st_size > 1_000_000, "APK missing/truncated"
    with zipfile.ZipFile(path) as apk:
        assert apk.testzip() is None, "corrupt APK archive"
        for member in ("AndroidManifest.xml", "classes.dex", "lib/arm64-v8a/libunity.so",
                       "lib/arm64-v8a/libil2cpp.so"):
            assert member in apk.namelist(), f"missing required native APK file: {member}"
        assert apk.read("lib/arm64-v8a/libunity.so")[:4] == b"\x7fELF", "not a native Unity library"
        dex = [apk.read(n) for n in apk.namelist() if n.startswith("classes") and n.endswith(".dex")]
        for cls in (b"RealmUpdater;", b"UpdateProvider;"):
            assert any(cls in d for d in dex), f"native updater class missing: {cls!r}"
        manifest = apk.read("AndroidManifest.xml")
        for value in ("android.permission.REQUEST_INSTALL_PACKAGES", "com.sealofdepths.unitydemo.realm-update"):
            assert value.encode("utf-16le") in manifest or value.encode() in manifest, f"updater manifest missing: {value}"
    print(f"Native ARM64 Unity APK: {path.stat().st_size:,} bytes")
    print("Cryptographic verification is performed by apksigner next.")
elif target == "WebGL":
    web = Path(sys.argv[2]) if len(sys.argv) > 2 else root / "Web"
    assert not web.is_symlink(), "unexpected WebGL directory symlink"
    assert (web / "index.html").stat().st_size > 100, "HTML launcher missing"
    build = web / "Build"
    for extension in (".loader.js", ".framework.js", ".data", ".wasm"):
        files = list(build.glob("*" + extension))
        assert len(files) == 1 and files[0].stat().st_size > 100, f"invalid WebGL file: {extension}"
        if extension == ".wasm":
            with files[0].open("rb") as f:
                assert f.read(4) == b"\x00asm", "not native WebAssembly"
    for path in web.rglob("*"):
        assert not path.is_symlink(), "unexpected symlink in web export"
    print(f"Unity WebGL player: {sum(p.stat().st_size for p in web.rglob('*') if p.is_file()):,} bytes")
else:
    raise SystemExit("Expected Android or WebGL")
