using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using ProgramInformationV2.Components.Layout;
using ProgramInformationV2.Data.DataHelpers;
using ProgramInformationV2.Data.PageList;
using ProgramInformationV2.Data.Versioning;
using ProgramInformationV2.Search.Helpers;

namespace ProgramInformationV2.Components.Pages.Transfer {
    public partial class TransferToTest {
        public string FileType { get; set; } = "";
        public bool HasTest { get; set; }

        [CascadingParameter]
        public SidebarLayout Layout { get; set; } = default!;

        [Inject]
        protected BulkEditor BulkEditor { get; set; } = default!;
        [Inject]
        protected VersionManager VersionManager { get; set; } = default!;

        [Inject]
        protected IJSRuntime JsRuntime { get; set; } = default!;
        [Inject]
        protected SourceHelper SourceHelper { get; set; } = default!;


        public async Task Load() {
            var source = await Layout.CheckSource();
            if (source.EndsWith("!")) {
                await Layout.AddMessage("You are in a test environment -- this is not available in this environment.");
            } else if (FileType == "Programs") {
                await Layout.AddMessage("Deleting programs in test environment -- this may take a while.");
                var deleteMessage = await BulkEditor.DeleteAllPrograms(source + "!");
                await Layout.AddMessage($"{deleteMessage}. Transferring programs to test -- this may take a while.");
                var count = await VersionManager.CopyAllProgramsFromProduction(source);
                await Layout.AddMessage($"Programs transferred to test environment: {count}.");
            } else if (FileType == "Courses") {
                await Layout.AddMessage("Deleting courses in test environment -- this may take a while.");
                var deleteMessage = await BulkEditor.DeleteAllCourses(source + "!");
                await Layout.AddMessage($"{deleteMessage}. Transferring courses to test -- this may take a while.");
                var count = await VersionManager.CopyAllCoursesFromProduction(source);
                await Layout.AddMessage($"Courses transferred to test environment: {count}.");
            } else if (FileType == "RequirementSets") {
                await Layout.AddMessage("Deleting requirement sets in test environment -- this may take a while.");
                var deleteMessage = await BulkEditor.DeleteAllRequirementSets(source + "!");
                await Layout.AddMessage($"{deleteMessage}. Transferring requirement sets to test -- this may take a while.");
                var count = await VersionManager.CopyAllRequirementSetsFromProduction(source);
                await Layout.AddMessage($"Requirement sets transferred to test environment: {count}.");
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
