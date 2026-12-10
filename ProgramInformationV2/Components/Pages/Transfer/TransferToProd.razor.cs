using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using ProgramInformationV2.Components.Layout;
using ProgramInformationV2.Data.DataHelpers;
using ProgramInformationV2.Data.PageList;
using ProgramInformationV2.Data.Versioning;
using ProgramInformationV2.Search.Helpers;

namespace ProgramInformationV2.Components.Pages.Transfer {
    public partial class TransferToProd {
        public string FileType { get; set; } = "";
        public bool HasTest { get; set; }


        [CascadingParameter]
        public SidebarLayout Layout { get; set; } = default!;

        [Inject]
        protected BulkEditor BulkEditor { get; set; } = default!;
        [Inject]
        protected VersionManager VersionManager { get; set; } = default!;
        [Inject]
        protected FilterHelper FilterHelper { get; set; } = default!;

        [Inject]
        protected IJSRuntime JsRuntime { get; set; } = default!;
        [Inject]
        protected SourceHelper SourceHelper { get; set; } = default!;

        public async Task Load() {
            var source = await Layout.CheckSource();
            if (source.EndsWith("!")) {
                await Layout.AddMessage("You are in a test environment -- this is not available in this environment.");
            } else if (FileType == "Programs") {
                await Layout.AddMessage("Deleting programs -- this may take a while.");
                var deleteMessage = await BulkEditor.DeleteAllPrograms(source);
                await Layout.AddMessage($"{deleteMessage}. Transferring programs -- this may take a while.");
                var count = await VersionManager.TransferAllProgramsToProduction(source);
                await Layout.AddMessage($"Programs transferred to production: {count}.");
            } else {
                await Layout.AddMessage("Please choose a file type to download");
            }
        }

        protected override async Task OnInitializedAsync() {
            var sourceCode = await Layout.CheckSource();
            Layout.SetSidebar(SidebarEnum.TransferInformation, "Transfer Information");
            HasTest = await SourceHelper.DoesSourceHaveTest(sourceCode);
            await base.OnInitializedAsync();
        }
    }
}
