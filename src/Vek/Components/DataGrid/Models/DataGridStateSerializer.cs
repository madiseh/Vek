// Copyright (c) Vek 2021
// Vek licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vek;

/// <summary>
/// Source generation context for <see cref="DataGridPersistentState"/> serialization to support AOT/trimming.
/// </summary>
[JsonSerializable(typeof(DataGridPersistentState))]
[JsonSerializable(typeof(DataGridColumnPersistentState))]
[JsonSerializable(typeof(DataGridSortPersistentState))]
[JsonSerializable(typeof(DataGridFilterPersistentState))]
internal partial class DataGridJsonSerializerContext : JsonSerializerContext
{
}

/// <summary>
/// Helper for serializing and deserializing <see cref="DataGridPersistentState"/> to and from JSON.
/// </summary>
public static class DataGridStateSerializer
{
    private static readonly JsonSerializerOptions DefaultOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        TypeInfoResolver = DataGridJsonSerializerContext.Default
    };

    /// <summary>
    /// Serializes the persistent layout state to a formatted JSON string.
    /// </summary>
    /// <param name="state">The persistent state to serialize.</param>
    /// <param name="options">Optional JSON serializer options.</param>
    /// <returns>A JSON string representation of the grid layout state.</returns>
    [UnconditionalSuppressMessage("Trimming", "IL2026:Members annotated with 'RequiresUnreferencedCodeAttribute' require dynamic access", Justification = "Types are registered in DataGridJsonSerializerContext")]
    public static string Serialize(DataGridPersistentState state, JsonSerializerOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        return JsonSerializer.Serialize(state, options ?? DefaultOptions);
    }

    /// <summary>
    /// Deserializes a JSON string into a <see cref="DataGridPersistentState"/> instance.
    /// </summary>
    /// <param name="json">The JSON string containing the persisted layout state.</param>
    /// <param name="options">Optional JSON serializer options.</param>
    /// <returns>The deserialized <see cref="DataGridPersistentState"/>, or <c>null</c> if the JSON is null or empty.</returns>
    [UnconditionalSuppressMessage("Trimming", "IL2026:Members annotated with 'RequiresUnreferencedCodeAttribute' require dynamic access", Justification = "Types are registered in DataGridJsonSerializerContext")]
    public static DataGridPersistentState? Deserialize(string? json, JsonSerializerOptions? options = null)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<DataGridPersistentState>(json, options ?? DefaultOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
