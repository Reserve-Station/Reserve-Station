// SPDX-FileCopyrightText: 2026 echonyte/echotry
// SPDX-FileCopyrightText: 2026 Reserve Station
// SPDX-License-Identifier: AGPL-3.0-or-later

#nullable enable
using Content.Client.Guidebook;
using Content.Client._Reserve.Guidebook;
using Content.Client._Reserve.Guidebook.Controls;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.UnitTesting;

namespace Content.IntegrationTests.Tests._Reserve.Guidebook;

[TestFixture]
[TestOf(typeof(GuideImageEmbed))]
public sealed class GuideImageEmbedTest
{
    private const string TestGifPath = "/Textures/_Reserve/Guidebook/TestGuidebook/example_animation.gif";
    [Test]
    public async Task ParsePngImageWithCaptionAndScale()
    {
        await using var pair = await PoolManager.GetServerClient();
        var client = pair.Client;
        await client.WaitIdleAsync();
        var parser = client.ResolveDependency<DocumentParsingManager>();

        Control ctrl = default!;
        await client.WaitPost(() =>
        {
            ctrl = new Control();
            var markup = @"<GuideImageEmbed Path=""/Textures/Interface/eject.png"" Caption=""Eject"" Scale=""2"" Margin=""4 8"" />";
            Assert.That(parser.TryAddMarkup(ctrl, markup), Is.True);
        });

        Assert.That(ctrl.ChildCount, Is.EqualTo(1));
        var embed = ctrl.GetChild(0) as GuideImageEmbed;
        Assert.That(embed, Is.Not.Null);
        Assert.That(embed!.ImageView.Texture, Is.Not.Null);
        Assert.That(embed.Caption.Visible, Is.True);
        Assert.That(embed.Caption.Text, Is.EqualTo("Eject"));

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task ParsePngImageWithWidthPreservesAspectRatio()
    {
        await using var pair = await PoolManager.GetServerClient();
        var client = pair.Client;
        await client.WaitIdleAsync();
        var parser = client.ResolveDependency<DocumentParsingManager>();

        Control ctrl = default!;
        await client.WaitPost(() =>
        {
            ctrl = new Control();
            var markup = @"<GuideImageEmbed Path=""/Textures/Interface/eject.png"" Width=""64"" />";
            Assert.That(parser.TryAddMarkup(ctrl, markup), Is.True);
        });

        var embed = ctrl.GetChild(0) as GuideImageEmbed;
        Assert.That(embed, Is.Not.Null);
        Assert.That(embed!.ImageView.Stretch, Is.EqualTo(TextureRect.StretchMode.KeepAspectCentered));
        Assert.That(embed.ImageView.SetWidth, Is.EqualTo(64f).Within(0.01f));

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task ParseGifImageLoadsFrames()
    {
        await using var pair = await PoolManager.GetServerClient();
        var client = pair.Client;
        await client.WaitIdleAsync();
        var parser = client.ResolveDependency<DocumentParsingManager>();
        var resCache = client.ResolveDependency<IResourceCache>();
        var ui = client.ResolveDependency<IUserInterfaceManager>();

        Control ctrl = default!;
        GuideImageEmbed embed = default!;
        GuideGifResource gifRes = default!;
        await client.WaitPost(() =>
        {
            ctrl = new Control();
            var markup = $@"<GuideImageEmbed Path=""{TestGifPath}"" Caption=""Anim"" Width=""128"" />";
            Assert.That(parser.TryAddMarkup(ctrl, markup), Is.True);
            embed = (GuideImageEmbed) ctrl.GetChild(0);
            ui.WindowRoot.AddChild(ctrl);
            Assert.That(resCache.TryGetResource(TestGifPath, out gifRes!), Is.True);
        });

        Assert.That(embed.Caption.Text, Is.EqualTo("Anim"));
        Assert.That(await WaitForGifReady(client, gifRes!), Is.True);
        await client.WaitRunTicks(1);

        await client.WaitPost(() =>
        {
            Assert.That(embed.ImageView.Texture, Is.Not.Null);
            Assert.That(gifRes!.FrameCount, Is.GreaterThan(0));
            ui.WindowRoot.RemoveChild(ctrl);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task SharedGifControlsStaySynchronized()
    {
        await using var pair = await PoolManager.GetServerClient();
        var client = pair.Client;
        await client.WaitIdleAsync();

        var parser = client.ResolveDependency<DocumentParsingManager>();
        var resCache = client.ResolveDependency<IResourceCache>();
        var ui = client.ResolveDependency<IUserInterfaceManager>();
        const string markup = $@"<GuideImageEmbed Path=""{TestGifPath}"" />";

        Control ctrl1 = default!;
        Control ctrl2 = default!;
        GuideImageEmbed embed1 = default!;
        GuideImageEmbed embed2 = default!;
        GuideGifResource gifRes = default!;

        await client.WaitPost(() =>
        {
            ctrl1 = new Control();
            Assert.That(parser.TryAddMarkup(ctrl1, markup), Is.True);
            embed1 = (GuideImageEmbed) ctrl1.GetChild(0);
            ui.WindowRoot.AddChild(ctrl1);
            Assert.That(resCache.TryGetResource(TestGifPath, out gifRes!), Is.True);
        });

        Assert.That(await WaitForGifReady(client, gifRes!), Is.True);

        await client.WaitPost(() =>
        {
            ctrl2 = new Control();
            Assert.That(parser.TryAddMarkup(ctrl2, markup), Is.True);
            embed2 = (GuideImageEmbed) ctrl2.GetChild(0);
            ui.WindowRoot.AddChild(ctrl2);
        });

        await client.WaitRunTicks(2);

        await client.WaitPost(() =>
        {
            Assert.That(embed1.ImageView.Texture, Is.Not.Null);
            Assert.That(embed2.ImageView.Texture, Is.Not.Null);
            Assert.That(embed1.ImageView.Texture, Is.SameAs(embed2.ImageView.Texture));

            const uint sameFrame = 100;
            gifRes!.AdvanceFrame(sameFrame, 0.5f);
            var frameAfterFirst = gifRes.CurrentFrame;
            gifRes.AdvanceFrame(sameFrame, 0.5f);
            Assert.That(gifRes.CurrentFrame, Is.EqualTo(frameAfterFirst));

            ui.WindowRoot.RemoveChild(ctrl1);
            ui.WindowRoot.RemoveChild(ctrl2);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task RapidCloseAndReopenDuringDecodeSucceeds()
    {
        await using var pair = await PoolManager.GetServerClient();
        var client = pair.Client;
        await client.WaitIdleAsync();

        var parser = client.ResolveDependency<DocumentParsingManager>();
        var resCache = client.ResolveDependency<IResourceCache>();
        var ui = client.ResolveDependency<IUserInterfaceManager>();
        const string markup = $@"<GuideImageEmbed Path=""{TestGifPath}"" />";

        Control ctrl = default!;
        GuideGifResource gifRes = default!;

        await client.WaitPost(() =>
        {
            ctrl = new Control();
            Assert.That(parser.TryAddMarkup(ctrl, markup), Is.True);
            Assert.That(resCache.TryGetResource(TestGifPath, out gifRes!), Is.True);

            ui.WindowRoot.AddChild(ctrl);
            ui.WindowRoot.RemoveChild(ctrl);
            ui.WindowRoot.AddChild(ctrl);
        });

        var ready = await WaitForGifReady(client, gifRes!);
        Assert.That(ready, Is.True);

        await client.WaitPost(() =>
        {
            Assert.That(gifRes!.TryGetTexture(out var tex), Is.True);
            Assert.That(tex, Is.Not.Null);
            Assert.That(gifRes.FrameCount, Is.GreaterThan(0));
            ui.WindowRoot.RemoveChild(ctrl);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task GifFramesUnloadedWhenAllControlsExitTree()
    {
        await using var pair = await PoolManager.GetServerClient();
        var client = pair.Client;
        await client.WaitIdleAsync();

        var parser = client.ResolveDependency<DocumentParsingManager>();
        var resCache = client.ResolveDependency<IResourceCache>();
        var ui = client.ResolveDependency<IUserInterfaceManager>();
        const string markup = $@"<GuideImageEmbed Path=""{TestGifPath}"" />";

        Control ctrl1 = default!;
        Control ctrl2 = default!;
        GuideGifResource gifRes = default!;

        await client.WaitPost(() =>
        {
            ctrl1 = new Control();
            ctrl2 = new Control();
            Assert.That(parser.TryAddMarkup(ctrl1, markup), Is.True);
            Assert.That(parser.TryAddMarkup(ctrl2, markup), Is.True);
            Assert.That(resCache.TryGetResource(TestGifPath, out gifRes!), Is.True);

            ui.WindowRoot.AddChild(ctrl1);
            ui.WindowRoot.AddChild(ctrl2);
        });

        var ready = await WaitForGifReady(client, gifRes!);
        Assert.That(ready, Is.True);

        await client.WaitPost(() =>
        {
            Assert.That(gifRes!.FrameCount, Is.GreaterThan(0));
            ui.WindowRoot.RemoveChild(ctrl1);
            Assert.That(gifRes.FrameCount, Is.GreaterThan(0));
            ui.WindowRoot.RemoveChild(ctrl2);
            Assert.That(gifRes.FrameCount, Is.EqualTo(0));
            Assert.That(gifRes.TryGetTexture(out _), Is.False);

            ui.WindowRoot.AddChild(ctrl1);
        });

        ready = await WaitForGifReady(client, gifRes!);
        Assert.That(ready, Is.True);
        await client.WaitRunTicks(1);

        await client.WaitPost(() =>
        {
            var embed1 = (GuideImageEmbed) ctrl1.GetChild(0);
            Assert.That(gifRes!.TryGetTexture(out var tex), Is.True);
            Assert.That(tex, Is.Not.Null);
            Assert.That(embed1.ImageView.Texture, Is.Not.Null);
            ui.WindowRoot.RemoveChild(ctrl1);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task UnmountedControlReloadsAfterResourceReleased()
    {
        await using var pair = await PoolManager.GetServerClient();
        var client = pair.Client;
        await client.WaitIdleAsync();

        var parser = client.ResolveDependency<DocumentParsingManager>();
        var resCache = client.ResolveDependency<IResourceCache>();
        var ui = client.ResolveDependency<IUserInterfaceManager>();
        const string markup = $@"<GuideImageEmbed Path=""{TestGifPath}"" />";

        Control ctrl1 = default!;
        Control ctrl2 = default!;
        GuideImageEmbed embed2 = default!;
        GuideGifResource gifRes = default!;

        await client.WaitPost(() =>
        {
            ctrl1 = new Control();
            Assert.That(parser.TryAddMarkup(ctrl1, markup), Is.True);
            ui.WindowRoot.AddChild(ctrl1);
            Assert.That(resCache.TryGetResource(TestGifPath, out gifRes!), Is.True);
        });

        Assert.That(await WaitForGifReady(client, gifRes!), Is.True);

        await client.WaitPost(() =>
        {
            ctrl2 = new Control();
            Assert.That(parser.TryAddMarkup(ctrl2, markup), Is.True);
            embed2 = (GuideImageEmbed) ctrl2.GetChild(0);
            Assert.That(embed2.ImageView.Texture, Is.Null);

            ui.WindowRoot.RemoveChild(ctrl1);
            Assert.That(gifRes.FrameCount, Is.EqualTo(0));
            Assert.That(gifRes.TryGetTexture(out _), Is.False);

            ui.WindowRoot.AddChild(ctrl2);
        });

        Assert.That(await WaitForGifReady(client, gifRes!), Is.True);
        await client.WaitRunTicks(1);

        await client.WaitPost(() =>
        {
            Assert.That(gifRes!.TryGetTexture(out var tex), Is.True);
            Assert.That(tex, Is.Not.Null);
            Assert.That(embed2.ImageView.Texture, Is.SameAs(tex));
            ui.WindowRoot.RemoveChild(ctrl2);
        });

        await pair.CleanReturnAsync();
    }

    private static async Task<bool> WaitForGifReady(
        RobustIntegrationTest.ClientIntegrationInstance client,
        GuideGifResource gifRes)
    {
        for (var i = 0; i < 600; i++)
        {
            var ready = false;
            await client.WaitPost(() => ready = gifRes.TryGetTexture(out _));
            if (ready)
                return true;

            await Task.Delay(25);
        }

        return false;
    }
}
