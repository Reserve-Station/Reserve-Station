// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Content.Client.Parallax.Data;
using Content.Shared.CCVar;
using Robust.Shared.Prototypes;
using Robust.Shared.Configuration;

namespace Content.Client.Parallax.Managers;

public sealed class ParallaxManager : IParallaxManager, IPostInjectInit // Reserve: implement IPostInjectInit
{
    [Dependency] private readonly IPrototypeManager _prototypeManager = default!;
    [Dependency] private readonly IConfigurationManager _configurationManager = default!;
    [Dependency] private readonly IDependencyCollection _deps = null!;

    private ISawmill _sawmill = Logger.GetSawmill("parallax");

    public Vector2 ParallaxAnchor { get; set; }

    private readonly Dictionary<string, ParallaxLayerPrepared[]> _parallaxesLQ = new();
    private readonly Dictionary<string, ParallaxLayerPrepared[]> _parallaxesHQ = new();

    private readonly Dictionary<string, CancellationTokenSource> _loadingParallaxes = new();

    // Reserve start: reload active quality when ParallaxLowQuality changes
    void IPostInjectInit.PostInject()
    {
        _configurationManager.OnValueChanged(CCVars.ParallaxLowQuality, OnLowQualityChanged);
    }

    private void OnLowQualityChanged(bool lowQuality)
    {
        var loaded = new HashSet<string>(_parallaxesLQ.Keys);
        loaded.UnionWith(_parallaxesHQ.Keys);
        loaded.UnionWith(_loadingParallaxes.Keys);

        foreach (var name in loaded)
        {
            if (IsLoaded(name))
                continue;

            UnloadParallax(name);
            _ = LoadParallaxByName(name);
        }
    }
    // Reserve end

    public bool IsLoaded(string name) => _configurationManager.GetCVar(CCVars.ParallaxLowQuality) ? _parallaxesLQ.ContainsKey(name) : _parallaxesHQ.ContainsKey(name); // Reserve: check active quality only

    public ParallaxLayerPrepared[] GetParallaxLayers(string name)
    {
        if (_configurationManager.GetCVar(CCVars.ParallaxLowQuality))
        {
            return !_parallaxesLQ.TryGetValue(name, out var lq) ? Array.Empty<ParallaxLayerPrepared>() : lq;
        }

        return !_parallaxesHQ.TryGetValue(name, out var hq) ? Array.Empty<ParallaxLayerPrepared>() : hq;
    }

    public void UnloadParallax(string name)
    {
        if (_loadingParallaxes.TryGetValue(name, out var loading))
        {
            _sawmill.Debug($"Cancelling loading parallax {name}");
            loading.Cancel();
            _loadingParallaxes.Remove(name, out _);
            return;
        }

        _sawmill.Debug($"Unloading parallax {name}");

        // Reserve start: avoid double-unloading shared LayersLQUseHQ arrays
        ParallaxLayerPrepared[]? lqLayers = null;
        if (_parallaxesLQ.Remove(name, out lqLayers))
        {
            foreach (var layer in lqLayers)
            {
                layer.Config.Texture.Unload(_deps);
            }
        }

        if (_parallaxesHQ.Remove(name, out var hqLayers) && !ReferenceEquals(lqLayers, hqLayers))
        {
            foreach (var layer in hqLayers)
            {
                layer.Config.Texture.Unload(_deps);
            }
        }
        // Reserve end
    }

    public async void LoadDefaultParallax()
    {
        _sawmill.Level = LogLevel.Info;
        await LoadParallaxByName("Default");
    }

    public async Task LoadParallaxByName(string name)
    {
        if (IsLoaded(name) || _loadingParallaxes.ContainsKey(name)) return; // Reserve: check active quality via IsLoaded

        // Cancel any existing load and setup the new cancellation token
        var token = new CancellationTokenSource();
        _loadingParallaxes[name] = token;
        var cancel = token.Token;

        // Begin (for real)
        _sawmill.Debug($"Loading parallax {name}");

        // Keep a list of layers we did successfully load, in case we have to cancel the load.
        var loadedLayers = new List<ParallaxLayerPrepared>();

        try
        {
            var parallaxPrototype = _prototypeManager.Index<ParallaxPrototype>(name);

            // Reserve start: load only active parallax quality unless LayersLQUseHQ
            var lowQuality = _configurationManager.GetCVar(CCVars.ParallaxLowQuality);
            var layersToLoad = parallaxPrototype.LayersLQUseHQ || !lowQuality
                ? parallaxPrototype.Layers
                : parallaxPrototype.LayersLQ;

            var layers = await LoadParallaxLayers(layersToLoad, loadedLayers, cancel);

            cancel.ThrowIfCancellationRequested();

            _loadingParallaxes.Remove(name);

            if (parallaxPrototype.LayersLQUseHQ)
            {
                _parallaxesLQ[name] = layers;
                _parallaxesHQ[name] = layers;
            }
            else if (lowQuality)
            {
                _parallaxesLQ[name] = layers;
            }
            else
            {
                _parallaxesHQ[name] = layers;
            }
            // Reserve end

            _sawmill.Verbose($"Loading parallax {name} completed");
        }
        catch (OperationCanceledException)
        {
            _sawmill.Verbose($"Loading parallax {name} cancelled");

            foreach (var loadedLayer in loadedLayers)
            {
                loadedLayer.Config.Texture.Unload(_deps);
            }
        }
        catch (Exception ex)
        {
            // Reserve start: only clear our own failed load entry
            if (_loadingParallaxes.TryGetValue(name, out var current) && ReferenceEquals(current, token))
                _loadingParallaxes.Remove(name);
            // Reserve end
            _sawmill.Error($"Failed to loaded parallax {name}: {ex}");
        }
    }

    private async Task<ParallaxLayerPrepared[]> LoadParallaxLayers(
        List<ParallaxLayerConfig> layersIn,
        List<ParallaxLayerPrepared> loadedLayers,
        CancellationToken cancel = default)
    {
        // Because this is async, make sure it doesn't change (prototype reloads could muck this up)
        // Since the tasks aren't awaited until the end, this should be fine
        var tasks = new Task<ParallaxLayerPrepared>[layersIn.Count];
        for (var i = 0; i < layersIn.Count; i++)
        {
            tasks[i] = LoadParallaxLayer(layersIn[i], loadedLayers, cancel);
        }
        return await Task.WhenAll(tasks);
    }

    private async Task<ParallaxLayerPrepared> LoadParallaxLayer(
        ParallaxLayerConfig config,
        List<ParallaxLayerPrepared> loadedLayers,
        CancellationToken cancel = default)
    {
        var prepared = new ParallaxLayerPrepared()
        {
            Texture = await config.Texture.GenerateTexture(cancel),
            Config = config
        };

        loadedLayers.Add(prepared);

        return prepared;
    }
}
