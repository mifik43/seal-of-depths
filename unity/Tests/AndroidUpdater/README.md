Run without Android or Unity, using JDK 17+ (the production transfer class is ordinary Java 8 source):

```sh
out="$(mktemp -d)"
javac -d "$out" unity/Assets/Plugins/Android/RealmUpdater.androidlib/src/main/java/com/sealofdepths/updater/UpdateTransfer.java unity/Tests/AndroidUpdater/UpdateTransferTest.java
java -cp "$out" com.sealofdepths.updater.UpdateTransferTest
rm -rf "$out"
```

This suite exercises the same transfer function invoked by the game's "Обновление" menu, with deterministic synthetic responses. It does not simulate Android permission or installer UI; test these on a device with successive same-signer releases.

C# bridge harness (compiles the real production source with UNITY_ANDROID and a fake Unity/JNI API): `dotnet run --project unity/Tests/AndroidUpdater/BridgeTests.csproj`. Covers startup, manual menu, Android pause/resume calls and first manual request without duplicate startup check.
