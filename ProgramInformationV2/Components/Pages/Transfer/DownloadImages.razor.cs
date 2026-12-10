using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using ProgramInformationV2.Components.Layout;
using ProgramInformationV2.Data.PageList;
using ProgramInformationV2.Data.Uploads;

namespace ProgramInformationV2.Components.Pages.Transfer {
    public partial class DownloadImages {
        public List<string> FileList { get; set; } = [];

        public int DownloadCount { get; set; }

        public int TotalFileCount { get; set; }

        public bool IsDownloading { get; set; }
        [CascadingParameter]
        public SidebarLayout Layout { get; set; } = default!;

        [Inject]
        protected UploadStorage UploadStorage { get; set; } = default!;

        [Inject]
        protected IJSRuntime JsRuntime { get; set; } = default!;

        public async Task Download() {
            var source = await Layout.CheckSource();
            FileList = [];
            DownloadCount = 0;
            TotalFileCount = 0;
            IsDownloading = true;
            StateHasChanged();

            await Layout.AddMessage("Starting download. You may need to allow multiple downloads in your browser.");

            var list = await UploadStorage.ListFiles(source + "-");
            TotalFileCount = list.Count;
            StateHasChanged();

            for (var i = 0; i < list.Count; i++) {
                var file = list[i];
                FileList.Add(file.Item2);

                await using var stream = await UploadStorage.OpenRead(file.Item2);
                using var streamRef = new DotNetStreamReference(stream);
                await JsRuntime.InvokeVoidAsync("downloadFileFromStream", file.Item1, streamRef);

                DownloadCount++;
                StateHasChanged();

                if (i < list.Count - 1) {
                    await Task.Delay(TimeSpan.FromSeconds(3));
                }
            }

            IsDownloading = false;
            StateHasChanged();
            await Layout.AddMessage($"Download finished. Number of files downloaded: {list.Count}");
        }

        protected override async Task OnInitializedAsync() {
            await Layout.CheckSource();
            Layout.SetSidebar(SidebarEnum.TransferInformation, "Transfer Information");
            base.OnInitialized();
        }

    }
}
