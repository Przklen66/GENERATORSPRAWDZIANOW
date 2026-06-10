using System;
using System.IO;
using System.Windows.Media.Imaging;

public static class ImageNormalizer
{
    public static string NormalizeImage(string inputPath)
    {
        // katalog tymczasowy systemu
        string folder = Path.Combine(
            Path.GetTempPath(),
            "gs_safe_images");

        Directory.CreateDirectory(folder);

        // unikalna nazwa pliku
        string fileName = Guid.NewGuid().ToString("N") + ".jpg";
        string outputPath = Path.Combine(folder, fileName);

        BitmapImage bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
        bitmap.UriSource = new Uri(inputPath);
        bitmap.Rotation = Rotation.Rotate0;
        bitmap.EndInit();
        bitmap.Freeze();

        WriteableBitmap wb = new WriteableBitmap(bitmap);

        JpegBitmapEncoder encoder = new JpegBitmapEncoder
        {
            QualityLevel = 90
        };
        encoder.Frames.Add(BitmapFrame.Create(wb));

        using (FileStream fs = new FileStream(outputPath, FileMode.Create))
        {
            encoder.Save(fs);
        }

        return outputPath;
    }
}
