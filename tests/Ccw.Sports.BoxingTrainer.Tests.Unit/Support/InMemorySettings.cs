using Ccw.Foundation.Abstractions;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Support;

/// <summary>A dictionary-backed <see cref="ISettings"/> for tests that need settings to be written and read back without any platform storage.</summary>
public sealed class InMemorySettings : ISettings
{
    /// <summary>Everything stored so far, by key.</summary>
    public Dictionary<string, object> Values { get; } = [];

    /// <summary>When set, storing a number throws, like a broken platform store.</summary>
    public bool Failing { get; set; }

    /// <inheritdoc />
    public int GetInt(string key, int defaultValue) => Values.TryGetValue(key, out var v) ? (int)v : defaultValue;

    /// <inheritdoc />
    public void SetInt(string key, int value) => Values[key] = Failing ? throw new InvalidOperationException("settings store down") : value;

    /// <inheritdoc />
    public double GetDouble(string key, double defaultValue) => Values.TryGetValue(key, out var v) ? (double)v : defaultValue;

    /// <inheritdoc />
    public void SetDouble(string key, double value) => Values[key] = value;

    /// <inheritdoc />
    public string GetString(string key, string defaultValue) => Values.TryGetValue(key, out var v) ? (string)v : defaultValue;

    /// <inheritdoc />
    public void SetString(string key, string value) => Values[key] = value;

    /// <inheritdoc />
    public bool GetBool(string key, bool defaultValue) => Values.TryGetValue(key, out var v) ? (bool)v : defaultValue;

    /// <inheritdoc />
    public void SetBool(string key, bool value) => Values[key] = value;

    /// <inheritdoc />
    public void Remove(string key) => Values.Remove(key);

    /// <inheritdoc />
    public void Clear() => Values.Clear();
}
