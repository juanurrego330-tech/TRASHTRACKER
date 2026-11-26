using Microsoft.Maui.Media;

namespace TrashTracker.Services
{
    public static class FotoService
    {
        // Abre la cámara y guarda la foto en la carpeta permanente de la app. Devuelve la ruta o null.
        public static async Task<string?> CapturarAsync()
        {
            if (!MediaPicker.Default.IsCaptureSupported) return null;

            FileResult? foto = await MediaPicker.Default.CapturePhotoAsync();
            if (foto == null) return null;

            string ruta = Path.Combine(FileSystem.AppDataDirectory,
                                       $"{Guid.NewGuid():N}{Path.GetExtension(foto.FileName)}");

            using Stream origen = await foto.OpenReadAsync();
            using FileStream destino = File.Create(ruta);
            await origen.CopyToAsync(destino);
            return ruta;
        }
    }
}