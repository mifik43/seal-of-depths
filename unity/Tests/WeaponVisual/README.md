Run `dotnet run --project unity/Tests/WeaponVisual/HeldWeaponSmoke.csproj`.
Compiles real inventory/persistence/range and visual mapping/attachment class against
a narrow Unity lifecycle double. Covers all seven classes, actual equip/unequip,
armour-independent stats, saved equipped weapon, new hand parent, deferred destruction
and duplicate suppression. Native imported FBX/camera test is registered via
`RealmInventorySmoke.Verify()`; run the normal Unity CI builder. Host tests do not
claim rendering on a physical Android device.
