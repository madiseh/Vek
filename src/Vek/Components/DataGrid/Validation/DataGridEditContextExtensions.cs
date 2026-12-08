using Microsoft.AspNetCore.Components.Forms;

namespace Vek;

internal static class DataGridEditContextExtensions
{
    internal static bool ValidateAndGetMessages(this EditContext editContext, out string[] messages)
    {
        var isValid = editContext.Validate();
        messages = editContext.GetValidationMessages()
            .Where(message => !string.IsNullOrWhiteSpace(message))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        return isValid && messages.Length == 0;
    }
}
