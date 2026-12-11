using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.Client.Options.UI;
using Content.Client.Options.UI.Tabs;
using Content.Shared._ES.Camera;
using Content.Shared._Reserve.Camera;
using Content.Shared.Camera;
using Content.Shared.CCVar;
using Robust.Client.UserInterface;
using Robust.Shared.Configuration;
using Robust.Shared.GameObjects;
using Robust.Shared.Maths;
using Robust.UnitTesting;

namespace Content.IntegrationTests.Tests._Reserve;

[TestFixture]
[TestOf(typeof(ESScreenshakeSystem))]
public sealed class ESScreenshakeTypeTests
{
    [Test]
    public async Task AccessibilityTabHasSeparateScreenShakeSliders()
    {
        await using var pair = await PoolManager.GetServerClient();
        var client = pair.Client;
        await client.WaitIdleAsync();

        var cfg = client.ResolveDependency<IConfigurationManager>();

        var prevGeneral = cfg.GetCVar(CCVars.ScreenShakeIntensity);
        var prevExplosion = cfg.GetCVar(CCVars.ExplosionScreenShakeIntensity);
        var prevMelee = cfg.GetCVar(CCVars.MeleeScreenShakeIntensity);

        await client.WaitPost(() =>
        {
            cfg.SetCVar(CCVars.ScreenShakeIntensity, 0.25f);
            cfg.SetCVar(CCVars.ExplosionScreenShakeIntensity, 0.5f);
            cfg.SetCVar(CCVars.MeleeScreenShakeIntensity, 0.75f);
        });

        await client.WaitAssertion(() =>
        {
            var tab = new AccessibilityTab();
            var sliders = CollectControls<OptionSlider>(tab).ToDictionary(s => s.Name!, s => s);

            Assert.That(sliders["ScreenShakeIntensitySlider"].Slider.Value, Is.EqualTo(0.25f).Within(0.01f));
            Assert.That(sliders["ExplosionScreenShakeIntensitySlider"].Slider.Value, Is.EqualTo(0.5f).Within(0.01f));
            Assert.That(sliders["MeleeScreenShakeIntensitySlider"].Slider.Value, Is.EqualTo(0.75f).Within(0.01f));
        });

        await client.WaitPost(() =>
        {
            cfg.SetCVar(CCVars.ScreenShakeIntensity, prevGeneral);
            cfg.SetCVar(CCVars.ExplosionScreenShakeIntensity, prevExplosion);
            cfg.SetCVar(CCVars.MeleeScreenShakeIntensity, prevMelee);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task ScreenshakeTypesScaleIndependently()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var server = pair.Server;
        var client = pair.Client;

        var map = await pair.CreateTestMap();
        var sPlayerMan = server.ResolveDependency<Robust.Server.Player.IPlayerManager>();
        var cPlayerMan = client.ResolveDependency<Robust.Client.Player.IPlayerManager>();
        var cfg = client.ResolveDependency<IConfigurationManager>();

        var prevReduced = cfg.GetCVar(CCVars.ReducedMotion);
        var prevGeneral = cfg.GetCVar(CCVars.ScreenShakeIntensity);
        var prevExplosion = cfg.GetCVar(CCVars.ExplosionScreenShakeIntensity);
        var prevMelee = cfg.GetCVar(CCVars.MeleeScreenShakeIntensity);

        EntityUid sPlayer = default;
        await server.WaitPost(() =>
        {
            sPlayer = server.EntMan.Spawn("MobHuman", map.MapCoords);
            var session = sPlayerMan.GetSessionById(client.Session!.UserId);
            sPlayerMan.SetAttachedEntity(session, sPlayer);
        });

        await pair.RunTicksSync(5);
        var cPlayer = cPlayerMan.LocalEntity!.Value;

        var shakeParams = new ESScreenshakeParameters(1f, 0.01f, 0.014f);

        // 1) Explosion shake scales only with ExplosionScreenShakeIntensity (and replicates type from server).
        await server.WaitPost(() =>
        {
            var sShake = server.EntMan.System<ESScreenshakeSystem>();
            sShake.Screenshake(sPlayer, shakeParams, null, ESScreenshakeType.Explosion);
        });
        await pair.RunTicksSync(3);

        await client.WaitPost(() =>
        {
            cfg.SetCVar(CCVars.ReducedMotion, false);
            cfg.SetCVar(CCVars.ScreenShakeIntensity, 0f);
            cfg.SetCVar(CCVars.MeleeScreenShakeIntensity, 0f);
            cfg.SetCVar(CCVars.ExplosionScreenShakeIntensity, 1f);
        });

        var explosionOffset = await SampleNonZeroOffset(client, cPlayer);
        Assert.That(explosionOffset, Is.Not.EqualTo(Vector2.Zero));

        await client.WaitPost(() =>
        {
            cfg.SetCVar(CCVars.ScreenShakeIntensity, 1f);
            cfg.SetCVar(CCVars.MeleeScreenShakeIntensity, 1f);
            cfg.SetCVar(CCVars.ExplosionScreenShakeIntensity, 0f);
        });

        await client.WaitAssertion(() =>
        {
            var comp = client.EntMan.GetComponent<ESScreenshakeComponent>(cPlayer);
            Assert.That(comp.Commands, Is.Not.Empty);
            Assert.That(GetShakeOffset(client, cPlayer), Is.EqualTo(Vector2.Zero));
        });

        // Clear commands before next type test.
        await server.WaitPost(() => server.EntMan.RemoveComponent<ESScreenshakeComponent>(sPlayer));
        await pair.RunTicksSync(3);

        // 2) Melee shake (both translation and rotation) scales only with MeleeScreenShakeIntensity.
        await server.WaitPost(() =>
        {
            var sShake = server.EntMan.System<ESScreenshakeSystem>();
            sShake.Screenshake(sPlayer, shakeParams, shakeParams, ESScreenshakeType.Melee);
        });
        await pair.RunTicksSync(3);

        await client.WaitPost(() =>
        {
            cfg.SetCVar(CCVars.ScreenShakeIntensity, 0f);
            cfg.SetCVar(CCVars.ExplosionScreenShakeIntensity, 0f);
            cfg.SetCVar(CCVars.MeleeScreenShakeIntensity, 1f);
        });

        var meleeOffset = await SampleNonZeroOffset(client, cPlayer);
        var meleeRot = await SampleNonZeroRotation(client, cPlayer);
        Assert.That(meleeOffset, Is.Not.EqualTo(Vector2.Zero));
        Assert.That(meleeRot, Is.Not.EqualTo(Angle.Zero));

        await client.WaitPost(() =>
        {
            cfg.SetCVar(CCVars.ScreenShakeIntensity, 1f);
            cfg.SetCVar(CCVars.ExplosionScreenShakeIntensity, 1f);
            cfg.SetCVar(CCVars.MeleeScreenShakeIntensity, 0f);
        });

        await client.WaitAssertion(() =>
        {
            var comp = client.EntMan.GetComponent<ESScreenshakeComponent>(cPlayer);
            Assert.That(comp.Commands, Is.Not.Empty);
            Assert.That(GetShakeOffset(client, cPlayer), Is.EqualTo(Vector2.Zero));
            Assert.That(GetShakeRotation(client, cPlayer), Is.EqualTo(Angle.Zero));
        });

        // Clear commands before General shake test.
        await server.WaitPost(() => server.EntMan.RemoveComponent<ESScreenshakeComponent>(sPlayer));
        await pair.RunTicksSync(3);

        // 3) General shake scales only with ScreenShakeIntensity, and ReducedMotion disables everything.
        await server.WaitPost(() =>
        {
            var sShake = server.EntMan.System<ESScreenshakeSystem>();
            sShake.Screenshake(sPlayer, shakeParams, shakeParams, ESScreenshakeType.General);
        });
        await pair.RunTicksSync(3);

        await client.WaitPost(() =>
        {
            cfg.SetCVar(CCVars.ScreenShakeIntensity, 1f);
            cfg.SetCVar(CCVars.ExplosionScreenShakeIntensity, 0f);
            cfg.SetCVar(CCVars.MeleeScreenShakeIntensity, 0f);
        });

        var generalOffset = await SampleNonZeroOffset(client, cPlayer);
        Assert.That(generalOffset, Is.Not.EqualTo(Vector2.Zero));

        await client.WaitPost(() =>
        {
            cfg.SetCVar(CCVars.ScreenShakeIntensity, 0f);
            cfg.SetCVar(CCVars.ExplosionScreenShakeIntensity, 1f);
            cfg.SetCVar(CCVars.MeleeScreenShakeIntensity, 1f);
        });

        await client.WaitAssertion(() =>
        {
            Assert.That(GetShakeOffset(client, cPlayer), Is.EqualTo(Vector2.Zero));
            Assert.That(GetShakeRotation(client, cPlayer), Is.EqualTo(Angle.Zero));
        });

        await client.WaitPost(() =>
        {
            cfg.SetCVar(CCVars.ScreenShakeIntensity, 1f);
            cfg.SetCVar(CCVars.ReducedMotion, true);
        });

        await client.WaitAssertion(() =>
        {
            Assert.That(GetShakeOffset(client, cPlayer), Is.EqualTo(Vector2.Zero));
            Assert.That(GetShakeRotation(client, cPlayer), Is.EqualTo(Angle.Zero));
        });

        await client.WaitPost(() =>
        {
            cfg.SetCVar(CCVars.ReducedMotion, prevReduced);
            cfg.SetCVar(CCVars.ScreenShakeIntensity, prevGeneral);
            cfg.SetCVar(CCVars.ExplosionScreenShakeIntensity, prevExplosion);
            cfg.SetCVar(CCVars.MeleeScreenShakeIntensity, prevMelee);
        });

        await pair.CleanReturnAsync();
    }

    private static Vector2 GetShakeOffset(RobustIntegrationTest.ClientIntegrationInstance client, EntityUid uid)
    {
        var ev = new GetEyeOffsetEvent();
        client.EntMan.EventBus.RaiseLocalEvent(uid, ref ev);
        return ev.Offset;
    }

    private static Angle GetShakeRotation(RobustIntegrationTest.ClientIntegrationInstance client, EntityUid uid)
    {
        var ev = new ESGetEyeRotationEvent();
        client.EntMan.EventBus.RaiseLocalEvent(uid, ref ev);
        return ev.Rotation;
    }

    private static async Task<Vector2> SampleNonZeroOffset(
        RobustIntegrationTest.ClientIntegrationInstance client,
        EntityUid uid)
    {
        var offset = Vector2.Zero;
        for (var i = 0; i < 10; i++)
        {
            await client.WaitPost(() => offset = GetShakeOffset(client, uid));
            if (offset != Vector2.Zero)
                return offset;
            await client.WaitRunTicks(1);
        }

        return offset;
    }

    private static async Task<Angle> SampleNonZeroRotation(
        RobustIntegrationTest.ClientIntegrationInstance client,
        EntityUid uid)
    {
        var rotation = Angle.Zero;
        for (var i = 0; i < 10; i++)
        {
            await client.WaitPost(() => rotation = GetShakeRotation(client, uid));
            if (rotation != Angle.Zero)
                return rotation;
            await client.WaitRunTicks(1);
        }

        return rotation;
    }

    private static List<T> CollectControls<T>(Control root) where T : Control
    {
        var result = new List<T>();
        Collect(root, result);
        return result;

        static void Collect(Control current, List<T> list)
        {
            if (current is T match)
                list.Add(match);

            foreach (var child in current.Children)
            {
                Collect(child, list);
            }
        }
    }
}
