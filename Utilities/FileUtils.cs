using Newtonsoft.Json;
using Picky8;
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Diagnostics;
using Picky8.Models;

public static class FileUtils
{

    public static FeederModel LoadFeederFromQRCode(string qr_code)
    {

        ProjectModel project = ProjectModel.Instance;
        String path = project.Path;
        String filename = ConvertToHashedFilename(qr_code, Constants.FEEDER_FILE_EXTENTION);
        FeederModel feeder = new FeederModel();
        try
        {
            using (StreamReader file = File.OpenText(path + "\\" + filename))
            {
                JsonSerializer serializer = new JsonSerializer();
                feeder = ((FeederModel)serializer.Deserialize(file, typeof(FeederModel)));
            }
        }
        catch
        {
            Debug.WriteLine("Can't find file: " + path + "\\" + filename);
        }
        return feeder;
    }

    /// <summary>
    /// Converts a given input string into a valid hashed filename.
    /// </summary>
    /// <param name="input">The input string to hash.</param>
    /// <param name="extension">The desired file extension (optional).</param>
    /// <returns>A valid hashed filename with the optional extension.</returns>
    public static string ConvertToHashedFilename(string input, string extension = "")
    {
        if (string.IsNullOrEmpty(input))
            throw new ArgumentException("Input cannot be null or empty.", nameof(input));

        // Generate a hash from the input string
        using (SHA256 sha256 = SHA256.Create())
        {
            byte[] hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(input));
            string hash = BitConverter.ToString(hashBytes).Replace("-", "").ToLower();

            // Append the extension if provided
            return string.IsNullOrEmpty(extension) ? hash : $"{hash}{extension}";
        }
    }


    /// <summary>
    /// Returns true if the file exists and is not locked by another process,
    /// retrying up to 2 seconds.
    /// </summary>
    public static bool WaitForFileReady(string path, int timeoutMilliseconds = 2000, int checkIntervalMs = 100)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();

        while (sw.ElapsedMilliseconds < timeoutMilliseconds)
        {
            if (!File.Exists(path))
            {
                Thread.Sleep(checkIntervalMs);
                continue;
            }

            try
            {
                using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None))
                    return true;
            }
            catch (IOException)
            {
                Thread.Sleep(checkIntervalMs);
            }
        }

        return false;
    }

}

