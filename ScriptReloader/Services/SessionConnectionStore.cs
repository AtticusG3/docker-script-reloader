using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ScriptReloader.Models;

namespace ScriptReloader.Services;

public static class SessionConnectionStore
{
    private static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ScriptReloader",
        "session.json");

    /// <summary>Loads remembered connection fields when present and valid.</summary>
    public static SessionLoadStatus TryLoad(ConnectionDraft draft, out string? failureReason)
    {
        failureReason = null;
        draft.Host = "";
        draft.Port = 22;
        draft.Username = "";
        draft.Password = "";
        draft.Remember = false;

        try
        {
            if (!File.Exists(FilePath))
            {
                return SessionLoadStatus.Absent;
            }

            var json = File.ReadAllText(FilePath);
            var dto = JsonSerializer.Deserialize<SavedConnectionDto>(json, AppJsonOptions.Read);
            if (dto is null)
            {
                failureReason = "Saved connection file is empty or unreadable.";
                return SessionLoadStatus.Invalid;
            }

            draft.Host = dto.Host ?? "";
            draft.Port = dto.Port is > 0 and <= 65535 ? dto.Port : 22;
            draft.Username = dto.Username ?? "";
            if (!string.IsNullOrEmpty(dto.PasswordProtected))
            {
                var cipher = Convert.FromBase64String(dto.PasswordProtected);
                var plain = ProtectedData.Unprotect(cipher, null, DataProtectionScope.CurrentUser);
                draft.Password = Encoding.UTF8.GetString(plain);
            }

            draft.Remember = true;
            return SessionLoadStatus.Loaded;
        }
        catch (CryptographicException)
        {
            failureReason = "Saved password could not be decrypted for this Windows user.";
            return SessionLoadStatus.Invalid;
        }
        catch (FormatException)
        {
            failureReason = "Saved connection file is corrupt.";
            return SessionLoadStatus.Invalid;
        }
        catch (JsonException)
        {
            failureReason = "Saved connection file is not valid JSON.";
            return SessionLoadStatus.Invalid;
        }
        catch (IOException ex)
        {
            failureReason = ex.Message;
            return SessionLoadStatus.Invalid;
        }
    }

    public static void Save(ConnectionDraft draft)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);

        string? protectedB64 = null;
        if (!string.IsNullOrEmpty(draft.Password))
        {
            var plainBytes = Encoding.UTF8.GetBytes(draft.Password);
            var cipher = ProtectedData.Protect(plainBytes, null, DataProtectionScope.CurrentUser);
            protectedB64 = Convert.ToBase64String(cipher);
        }

        var dto = new SavedConnectionDto
        {
            Host = draft.Host,
            Port = draft.Port,
            Username = draft.Username,
            PasswordProtected = protectedB64,
        };

        var json = JsonSerializer.Serialize(dto, AppJsonOptions.WriteIndented);
        var directory = Path.GetDirectoryName(FilePath)!;
        var tempPath = Path.Combine(directory, "session.json.tmp");
        File.WriteAllText(tempPath, json);
        File.Move(tempPath, FilePath, overwrite: true);
    }

    public static void Clear()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                File.Delete(FilePath);
            }
        }
        catch (IOException)
        {
            // ignore
        }
    }
}
