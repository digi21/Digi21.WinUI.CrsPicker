using System;
using System.ComponentModel;

namespace Digi21.WinUI.CrsPicker;

internal static class ErrorText
{
    // A WinRT error reaches .NET with the system description of its HRESULT ("Unspecified error" for E_FAIL) before the
    // message that Digi21.CrsKit.Interop gave it. Removes that description from ex.Message when a non-empty message follows
    // the description; otherwise returns ex.Message.
    public static string GetMessageWithoutSystemPrefix(Exception ex)
    {
        var message = ex.Message ?? string.Empty;
        var systemErrorMessage = new Win32Exception(ex.HResult).Message;
        if (systemErrorMessage.Length > 0 && message.StartsWith(systemErrorMessage, StringComparison.Ordinal))
        {
            var messageWithoutSystemPrefix = message[systemErrorMessage.Length..].TrimStart('\r', '\n', ' ');
            if (messageWithoutSystemPrefix.Length > 0) return messageWithoutSystemPrefix;
        }
        return message;
    }
}
