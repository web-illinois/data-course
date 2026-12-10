using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using ProgramInformationV2.Components.Layout;
using ProgramInformationV2.Data.PageList;
using ProgramInformationV2.Data.Uploads;

namespace ProgramInformationV2.Components.Pages.Transfer {
    public partial class DownloadImages {
        [CascadingParameter]
        public SidebarLayout Layout { get; set; } = default!;

        [Inject]
        protected UploadStorage UploadStorage { get; set; } = default!;

        [Inject]
        protected IJSRuntime JsRuntime { get; set; } = default!;

        public async Task Download() {
            var source = await Layout.CheckSource();
            await Layout.AddMessage("Starting download. You may need to allow multiple downloads in your browser.");
            var list = await UploadStorage.ListFiles(source + "-");
            foreach (var file in list) {
                await using var stream = await UploadStorage.OpenRead(file.Item2);
                using var streamRef = new DotNetStreamReference(stream);
                await JsRuntime.InvokeVoidAsync("downloadFileFromStream", file.Item1, streamRef);
            }
            await Layout.AddMessage($"Download finished. Number of files downloaded: {list.Count}");
        }

        protected override async Task OnInitializedAsync() {
            await Layout.CheckSource();
            Layout.SetSidebar(SidebarEnum.TransferInformation, "Transfer Information");
            base.OnInitialized();
        }

    }
}
