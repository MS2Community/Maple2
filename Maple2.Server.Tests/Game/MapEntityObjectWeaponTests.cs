using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Reflection;
using Maple2.Database.Context;
using Maple2.Database.Storage;
using Maple2.File.Flat.maplestory2library;
using Maple2.Model.Metadata;
using Maple2.Server.Game.Manager.Field;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using IngestMapEntityMapper = Maple2.File.Ingest.Mapper.MapEntityMapper;

namespace Maple2.Server.Tests.Game;

public class MapEntityObjectWeaponTests {
    private const string XBlock = "fixture";
    private static readonly Guid EntityId = Guid.Parse("11111111-2222-3333-4444-555555555555");
    private static readonly Vector3 Position = new(150, -300, 450);
    private static readonly Vector3 Rotation = new(1, 2, 3);

    [Test]
    public void DualRoleCubeKeepsItsGuidAndRegistersBothRolesAfterPersistence() {
        IMS2TriggerCube source = CreateSource<IMS2TriggerCube>(isObjectWeapon: true);
        MapEntity mapped = IngestMapEntityMapper.ParseMap(XBlock, [source]).Single();
        Assert.That(mapped.Guid, Is.EqualTo(EntityId));
        Assert.That(mapped.XBlock, Is.EqualTo(XBlock));

        var cube = (Ms2TriggerCube) RoundTrip(mapped.Block);
        Assert.That(cube.ObjectWeapon, Is.Not.Null);
        ObjectWeapon weapon = cube.ObjectWeapon!;
        Assert.Multiple(() => {
            Assert.That(cube.TriggerId, Is.EqualTo(42));
            Assert.That(cube.Visible, Is.False);
            Assert.That(weapon.ItemIds, Is.EqualTo(new[] { 123, 456 }));
            Assert.That(weapon.Position, Is.EqualTo(source.Position));
            Assert.That(weapon.Rotation, Is.EqualTo(source.Rotation));
            Assert.That(weapon.RespawnTick, Is.EqualTo(1234));
            Assert.That(weapon.ActiveDistance, Is.EqualTo(750f));
            Assert.That(weapon.SpawnNpcId, Is.EqualTo(77));
            Assert.That(weapon.SpawnNpcCount, Is.EqualTo(2));
            Assert.That(weapon.SpawnNpcRate, Is.EqualTo(0.25f));
            Assert.That(weapon.SpawnNpcLifeTick, Is.EqualTo(6789));
        });

        var restored = new MapEntity(mapped.XBlock, mapped.Guid, mapped.Name) { Block = cube };
        MapEntityMetadata metadata = MapEntityStorage.Create([restored]);
        var triggers = new TriggerCollection(metadata);
        Assert.That(triggers.Cubes[42].Visible, Is.False);
        triggers.Cubes[42].Visible = true;
        Assert.That(metadata.ObjectWeapons[weapon.Position], Is.SameAs(weapon));
    }

    [Test]
    public void OrdinaryTriggerCubeDoesNotGainAnObjectWeapon() {
        IMS2TriggerCube source = CreateSource<IMS2TriggerCube>(isObjectWeapon: false);
        MapEntity mapped = IngestMapEntityMapper.ParseMap(XBlock, [source]).Single();
        ValueConverter converter = GetMapBlockConverter();
        var json = (string) converter.ConvertToProvider(mapped.Block)!;
        Assert.That(json, Does.Not.Contain(nameof(Ms2TriggerCube.ObjectWeapon)));
        var cube = (Ms2TriggerCube) converter.ConvertFromProvider(json)!;
        var restored = new MapEntity(mapped.XBlock, mapped.Guid, mapped.Name) { Block = cube };
        MapEntityMetadata metadata = MapEntityStorage.Create([restored]);
        Assert.Multiple(() => {
            Assert.That(cube.ObjectWeapon, Is.Null);
            Assert.That(metadata.Trigger.Cubes.Single().TriggerId, Is.EqualTo(42));
            Assert.That(metadata.ObjectWeapons, Is.Empty);
        });
    }

    [Test]
    public void OrdinaryObjectWeaponStillRegistersOnItsOwn() {
        IMS2PhysXProp source = CreateSource<IMS2PhysXProp>(isObjectWeapon: true, spawnNpc: false);
        MapEntity mapped = IngestMapEntityMapper.ParseMap(XBlock, [source]).Single();
        var weapon = (ObjectWeapon) RoundTrip(mapped.Block);
        var restored = new MapEntity(mapped.XBlock, mapped.Guid, mapped.Name) { Block = weapon };
        MapEntityMetadata metadata = MapEntityStorage.Create([restored]);
        Assert.Multiple(() => {
            Assert.That(mapped.Guid, Is.EqualTo(EntityId));
            Assert.That(weapon.ItemIds, Is.EqualTo(new[] { 123, 456 }));
            Assert.That(weapon.SpawnNpcCount, Is.Zero);
            Assert.That(metadata.Trigger.Cubes, Is.Empty);
            Assert.That(metadata.ObjectWeapons[weapon.Position], Is.SameAs(weapon));
        });
    }

    private static ValueConverter GetMapBlockConverter() {
        var options = new DbContextOptionsBuilder<MetadataContext>()
            .UseMySql("Server=localhost;Database=unused", new MySqlServerVersion(new Version(8, 0, 0)))
            .Options;
        using var context = new MetadataContext(options);
        return context.Model.FindEntityType(typeof(MapEntity))!.FindProperty(nameof(MapEntity.Block))!.GetTypeMapping().Converter!;
    }

    private static MapBlock RoundTrip(MapBlock block) {
        ValueConverter converter = GetMapBlockConverter();
        return (MapBlock) converter.ConvertFromProvider(converter.ConvertToProvider(block))!;
    }

    private static T CreateSource<T>(bool isObjectWeapon, bool spawnNpc = true) where T : class {
        T source = DispatchProxy.Create<T, MapObjectFixture>();
        var values = ((MapObjectFixture) (object) source).Values;
        values["EntityId"] = EntityId.ToString();
        values["EntityName"] = "object-weapon-fixture";
        values["TriggerObjectID"] = 42;
        values["IsVisible"] = false;
        values["IsObjectWeapon"] = isObjectWeapon;
        values["ObjectWeaponItemCode"] = "123,456";
        values["Position"] = Position;
        values["Rotation"] = Rotation;
        values["ObjectWeaponRespawnTick"] = 1234;
        values["ObjectWeaponActiveDistance"] = 750f;
        values["ObjectWeaponSpawnNpcCode"] = spawnNpc ? 77 : 0;
        values["ObjectWeaponSpawnNpcCount"] = 2;
        values["ObjectWeaponSpawnNpcRate"] = 0.25f;
        values["ObjectWeaponSpawnNpcLifeTick"] = 6789;
        return source;
    }

    public class MapObjectFixture : DispatchProxy {
        public Dictionary<string, object> Values { get; } = new();

        protected override object? Invoke(MethodInfo? method, object?[]? args) {
            if (method == null || !method.Name.StartsWith("get_", StringComparison.Ordinal)) {
                throw new NotSupportedException();
            }
            if (!Values.TryGetValue(method.Name[4..], out object? value)) {
                return method.ReturnType.IsValueType ? Activator.CreateInstance(method.ReturnType) : null;
            }
            return method.ReturnType.IsInstanceOfType(value)
                ? value
                : Convert.ChangeType(value, method.ReturnType, CultureInfo.InvariantCulture);
        }
    }
}
