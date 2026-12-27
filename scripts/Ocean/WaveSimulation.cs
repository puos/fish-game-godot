using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Godot;

namespace FishingGame.Ocean;

// GodotOceanWaves의 wave_generator.gd, render_context.gd를 C#으로 옮긴 것
public sealed class WaveSimulation : IDisposable
{
    private const string ShaderFolder = "res://third_party/godot_ocean_waves/compute/";
    private const float Gravity = 9.81f;
    private const float WaterDepth = 20f;

    private readonly record struct Pass(Rid Pipeline, Rid[] Sets, uint X, uint Y, uint Z);

    private readonly RenderingDevice _device = RenderingServer.GetRenderingDevice();
    private readonly List<Rid> _owned = [];
    private readonly IReadOnlyList<WaveCascade> _cascades;
    private readonly bool[] _spectrumReady;
    private readonly bool[] _reading;
    private readonly Pass _spectrum, _modulate, _fft, _transpose, _unpack;
    private float _time;
    private bool _disposed;

    public int MapSize { get; }
    public Rid DisplacementMap { get; }
    public Rid NormalMap { get; }

    public WaveSimulation(IReadOnlyList<WaveCascade> cascades, int mapSize)
    {
        _cascades = cascades;
        _spectrumReady = new bool[cascades.Count];
        _reading = new bool[cascades.Count];
        MapSize = mapSize;

        // 레이어가 하나면 배열 텍스처로 만들어지지 않는다
        uint layers = (uint)Math.Max(2, cascades.Count);
        uint size = (uint)mapSize;
        uint stages = (uint)Math.Log2(mapSize);

        Rid spectrumMap = CreateTexture(RenderingDevice.DataFormat.R16G16B16A16Sfloat, layers, 0);
        const RenderingDevice.TextureUsageBits sampled =
            RenderingDevice.TextureUsageBits.SamplingBit | RenderingDevice.TextureUsageBits.CanUpdateBit;
        DisplacementMap = CreateTexture(RenderingDevice.DataFormat.R16G16B16A16Sfloat, layers, sampled);
        NormalMap = CreateTexture(RenderingDevice.DataFormat.R16G16B16A16Sfloat, layers, sampled);
        Rid butterflies = Own(_device.StorageBufferCreate(stages * size * 16));
        Rid fftBuffer = Own(_device.StorageBufferCreate(layers * size * size * 4 * 2 * 8));

        const RenderingDevice.UniformType image = RenderingDevice.UniformType.Image;
        const RenderingDevice.UniformType buffer = RenderingDevice.UniformType.StorageBuffer;

        Rid spectrumShader = LoadShader("spectrum_compute");
        Rid modulateShader = LoadShader("spectrum_modulate");
        Rid butterflyShader = LoadShader("fft_butterfly");
        Rid fftShader = LoadShader("fft_compute");
        Rid transposeShader = LoadShader("transpose");
        Rid unpackShader = LoadShader("fft_unpack");

        Rid spectrumSet = CreateSet(spectrumShader, 0, (spectrumMap, image));
        Rid spectrumReadSet = CreateSet(modulateShader, 0, (spectrumMap, image));
        Rid butterflySet = CreateSet(butterflyShader, 0, (butterflies, buffer));
        Rid fftSet = CreateSet(fftShader, 0, (butterflies, buffer), (fftBuffer, buffer));
        Rid fftBufferSet = CreateSet(modulateShader, 1, (fftBuffer, buffer));
        Rid mapsSet = CreateSet(unpackShader, 0, (DisplacementMap, image), (NormalMap, image));

        _spectrum = CreatePass(spectrumShader, [spectrumSet], size / 16, size / 16, 1);
        _modulate = CreatePass(modulateShader, [spectrumReadSet, fftBufferSet], size / 16, size / 16, 1);
        _fft = CreatePass(fftShader, [fftSet], 1, size, 4);
        _transpose = CreatePass(transposeShader, [fftSet], size / 32, size / 32, 4);
        _unpack = CreatePass(unpackShader, [mapsSet, fftBufferSet], size / 16, size / 16, 1);

        long list = _device.ComputeListBegin();
        Dispatch(list, CreatePass(butterflyShader, [butterflySet], size / 2 / 64, stages, 1), []);
        _device.ComputeListEnd();
    }

    public void Update(float delta)
    {
        _time += delta;
        long list = _device.ComputeListBegin();
        for (int i = 0; i < _cascades.Count; i++) UpdateCascade(list, i, delta);
        _device.ComputeListEnd();
    }

    public void ReadDisplacement(int cascade, Action<Half[]> onRead)
    {
        if (_reading[cascade]) return;
        _reading[cascade] = true;
        _device.TextureGetDataAsync(DisplacementMap, (uint)cascade, Callable.From<byte[]>(bytes =>
        {
            _reading[cascade] = false;
            if (!_disposed) onRead(MemoryMarshal.Cast<byte, Half>(bytes).ToArray());
        }));
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        for (int i = _owned.Count - 1; i >= 0; i--) _device.FreeRid(_owned[i]);
        _owned.Clear();
    }

    private void UpdateCascade(long list, int index, float delta)
    {
        WaveCascade c = _cascades[index];

        if (!_spectrumReady[index])
        {
            _spectrumReady[index] = true;
            float fetch = c.FetchLength * 1000f;
            float alpha = 0.076f * MathF.Pow(c.WindSpeed * c.WindSpeed / (fetch * Gravity), 0.22f);
            float peak = 22f * MathF.Pow(Gravity * Gravity / (c.WindSpeed * fetch), 1f / 3f);
            Dispatch(list, _spectrum, Push(
                1234 + index * 811, -4321 + index * 577, c.TileLength.X, c.TileLength.Y, alpha, peak,
                c.WindSpeed, Mathf.DegToRad(c.WindDirection), WaterDepth, c.Swell, c.Detail, c.Spread, index));
        }

        // 캐스케이드끼리 파도가 겹쳐 보이지 않게 시작 시각을 다르게 둔다
        float time = 120f + MathF.PI * index + _time;
        Dispatch(list, _modulate, Push(c.TileLength.X, c.TileLength.Y, WaterDepth, time, index));

        byte[] cascade = Push(index);
        Dispatch(list, _fft, cascade);
        Dispatch(list, _transpose, cascade);
        Dispatch(list, _fft, cascade);

        float foamGrow = delta * c.FoamAmount * 7.5f;
        float foamDecay = delta * MathF.Max(0.5f, 10f - c.FoamAmount) * 1.15f;
        Dispatch(list, _unpack, Push(index, c.Whitecap, foamGrow, foamDecay));
    }

    private void Dispatch(long list, Pass pass, byte[] push)
    {
        _device.ComputeListBindComputePipeline(list, pass.Pipeline);
        if (push.Length > 0) _device.ComputeListSetPushConstant(list, push, (uint)push.Length);
        for (int i = 0; i < pass.Sets.Length; i++) _device.ComputeListBindUniformSet(list, pass.Sets[i], (uint)i);
        _device.ComputeListDispatch(list, pass.X, pass.Y, pass.Z);
        _device.ComputeListAddBarrier(list);
    }

    private static byte[] Push(params ReadOnlySpan<object> values)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        foreach (object value in values)
        {
            if (value is int integer) writer.Write(integer);
            else writer.Write((float)value);
        }
        return stream.ToArray();
    }

    private Rid Own(Rid rid)
    {
        if (!rid.IsValid) throw new InvalidOperationException("바다 계산용 GPU 자원을 만들지 못했습니다.");
        _owned.Add(rid);
        return rid;
    }

    private Rid LoadShader(string name)
    {
        var file = GD.Load<RDShaderFile>($"{ShaderFolder}{name}.glsl");
        return Own(_device.ShaderCreateFromSpirV(file.GetSpirV()));
    }

    private Rid CreateTexture(RenderingDevice.DataFormat format, uint layers, RenderingDevice.TextureUsageBits extra)
    {
        using var description = new RDTextureFormat
        {
            Width = (uint)MapSize,
            Height = (uint)MapSize,
            ArrayLayers = layers,
            Format = format,
            TextureType = RenderingDevice.TextureType.Type2DArray,
            UsageBits = RenderingDevice.TextureUsageBits.StorageBit
                | RenderingDevice.TextureUsageBits.CanCopyFromBit | extra,
        };
        using var view = new RDTextureView();
        return Own(_device.TextureCreate(description, view));
    }

    private Rid CreateSet(Rid shader, uint set, params (Rid Id, RenderingDevice.UniformType Type)[] resources)
    {
        var uniforms = new Godot.Collections.Array<RDUniform>();
        for (int i = 0; i < resources.Length; i++)
        {
            var uniform = new RDUniform { Binding = i, UniformType = resources[i].Type };
            uniform.AddId(resources[i].Id);
            uniforms.Add(uniform);
        }
        return Own(_device.UniformSetCreate(uniforms, shader, set));
    }

    private Pass CreatePass(Rid shader, Rid[] sets, uint x, uint y, uint z) =>
        new(Own(_device.ComputePipelineCreate(shader)), sets, x, y, z);
}
