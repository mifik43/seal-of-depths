"""Loopback-only test TLS termination. Production uses a hardened proxy."""
import asyncio, os, ssl
async def relay(reader, writer):
    try:
        upstream_r, upstream_w = await asyncio.open_connection("127.0.0.1", 9080)
        async def copy(src,dst):
            try:
                while data := await src.read(65536):
                    dst.write(data)
                    await dst.drain()
            except (ConnectionError, asyncio.CancelledError):
                pass
            finally:
                dst.close()
        await asyncio.gather(copy(reader,upstream_w),copy(upstream_r,writer),return_exceptions=True)
    finally:
        writer.close()
async def main():
    context=ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
    context.minimum_version=ssl.TLSVersion.TLSv1_2
    context.load_cert_chain(os.environ["SEAL_TEST_CERT"],os.environ["SEAL_TEST_KEY"])
    async with await asyncio.start_server(relay,"127.0.0.1",19082,ssl=context) as server:
        print("TLS relay listening",flush=True)
        await server.serve_forever()
asyncio.run(main())
