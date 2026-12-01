// Copyright (c) Vek 2021
// Vek licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

namespace Vek;

internal sealed class DataGridFilterItem
{
    internal DataGridFilterItem(object? value, string text)
    {
        Value = value;
        Text = text;
    }

    internal object? Value { get; }

    internal string Text { get; }

    internal bool Selected { get; set; }
}
