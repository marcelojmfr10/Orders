using CurrieTechnologies.Razor.SweetAlert2;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Orders.Frontend.Shared
{
    public partial class InputImg
    {
        private const long MaxImageBytes = 5 * 1024 * 1024;
        private string? imageBase64;

        [Inject] private SweetAlertService SweetAlertService { get; set; } = null!;

        [Parameter] public string Label { get; set; } = "Imagen";
        [Parameter] public string? ImageURL { get; set; } 
        [Parameter] public EventCallback<string> ImageSelected { get; set; }

        private async Task OnChange(InputFileChangeEventArgs e)
        {
            var imagenes = e.GetMultipleFiles();
            foreach (var imagen in imagenes)
            {
                if (imagen.Size > MaxImageBytes)
                {
                    await SweetAlertService.FireAsync("Error", "La imagen no puede superar 5 MB.", SweetAlertIcon.Error);
                    continue;
                }

                using var stream = imagen.OpenReadStream(MaxImageBytes);
                using var memory = new MemoryStream();
                await stream.CopyToAsync(memory);
                imageBase64 = Convert.ToBase64String(memory.ToArray());
                ImageURL = null;
                await ImageSelected.InvokeAsync(imageBase64);
                StateHasChanged();
            }
        }
    }
}