using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Graphics.Imaging;
using Windows.Storage;
using Windows.Storage.Streams;

namespace MusicPlayer.Helpers;

public enum ThumbnailSize
{
    Small = 64,
    Medium = 256,
    Large = 512,
    Original = 0
}

public static class ImageHelper
{
    public static async Task<BitmapImage?> LoadImageAsync(string? imagePath)
    {
        if (string.IsNullOrEmpty(imagePath) || !File.Exists(imagePath))
        {
            return null;
        }

        try
        {
            var file = await StorageFile.GetFileFromPathAsync(imagePath);
            var bitmap = new BitmapImage();
            await bitmap.SetSourceAsync(await file.OpenReadAsync());
            return bitmap;
        }
        catch
        {
            return null;
        }
    }

    public static async Task<string?> GenerateThumbnailAsync(string originalPath, ThumbnailSize size, string outputPath)
    {
        try
        {
            var originalFile = await StorageFile.GetFileFromPathAsync(originalPath);
            
            // Create destination file
            var outputFolder = await StorageFolder.GetFolderFromPathAsync(Path.GetDirectoryName(outputPath)!);
            var outputFileName = Path.GetFileName(outputPath);
            var outputFile = await outputFolder.CreateFileAsync(outputFileName, CreationCollisionOption.ReplaceExisting);
            
            using var inputStream = await originalFile.OpenReadAsync();
            var decoder = await BitmapDecoder.CreateAsync(inputStream);
            
            // Calculate target dimensions preserving aspect ratio
            var targetSize = (uint)size;
            var originalWidth = decoder.PixelWidth;
            var originalHeight = decoder.PixelHeight;
            var aspectRatio = (double)originalWidth / originalHeight;
            
            uint targetWidth, targetHeight;
            if (aspectRatio > 1)
            {
                targetWidth = targetSize;
                targetHeight = (uint)(targetSize / aspectRatio);
            }
            else
            {
                targetWidth = (uint)(targetSize * aspectRatio);
                targetHeight = targetSize;
            }
            
            var transform = new BitmapTransform
            {
                ScaledWidth = targetWidth,
                ScaledHeight = targetHeight,
                InterpolationMode = BitmapInterpolationMode.Fant
            };
            
            var pixelData = await decoder.GetPixelDataAsync(
                BitmapPixelFormat.Bgra8,
                BitmapAlphaMode.Premultiplied,
                transform,
                ExifOrientationMode.RespectExifOrientation,
                ColorManagementMode.DoNotColorManage);
            
            using var outputStream = await outputFile.OpenAsync(FileAccessMode.ReadWrite);
            var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.JpegEncoderId, outputStream);
            
            encoder.SetPixelData(
                BitmapPixelFormat.Bgra8,
                BitmapAlphaMode.Premultiplied,
                targetWidth,
                targetHeight,
                96,
                96,
                pixelData.DetachPixelData());
            
            await encoder.FlushAsync();
            return outputPath;
        }
        catch
        {
            return null;
        }
    }

    public static async Task<Dictionary<ThumbnailSize, string>> GenerateAllThumbnailsAsync(string originalPath, string basePath)
    {
        var results = new Dictionary<ThumbnailSize, string>();
        var sizes = new[] { ThumbnailSize.Small, ThumbnailSize.Medium, ThumbnailSize.Large };
        
        foreach (var size in sizes)
        {
            var outputPath = $"{basePath}_{(int)size}.jpg";
            var result = await GenerateThumbnailAsync(originalPath, size, outputPath);
            if (result != null)
            {
                results[size] = result;
            }
        }
        
        return results;
    }

    public static async Task<BitmapImage?> LoadImageFromBytesAsync(byte[] imageBytes)
    {
        try
        {
            using var stream = new InMemoryRandomAccessStream();
            await stream.WriteAsync(imageBytes.AsBuffer());
            stream.Seek(0);
            
            var bitmap = new BitmapImage();
            await bitmap.SetSourceAsync(stream);
            return bitmap;
        }
        catch
        {
            return null;
        }
    }

    public static async Task<byte[]?> GetImageBytesAsync(string imagePath)
    {
        try
        {
            var file = await StorageFile.GetFileFromPathAsync(imagePath);
            var buffer = await FileIO.ReadBufferAsync(file);
            return buffer.ToArray();
        }
        catch
        {
            return null;
        }
    }

    public static BitmapImage? GetPlaceholderImage()
    {
        // Return null for now - can be enhanced with a default image resource
        return null;
    }
}

