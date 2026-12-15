using Microsoft.AspNetCore.Components;
using ProgramInformationV2.Components.Layout;
using ProgramInformationV2.Data.DataHelpers;
using ProgramInformationV2.Data.DataModels;
using ProgramInformationV2.Data.FieldList;
using ProgramInformationV2.Data.PageList;
using ProgramInformationV2.Data.Versioning;
using ProgramInformationV2.Search.Getters;
using ProgramInformationV2.Search.Setters;

namespace ProgramInformationV2.Components.Pages.Program {

    public partial class Technical {
        public bool HasTest { get; set; }
        public IEnumerable<FieldItem> FieldItems { get; set; } = default!;

        [CascadingParameter]
        public SidebarLayout Layout { get; set; } = default!;

        public Search.Models.Program ProgramItem { get; set; } = default!;

        [Inject]
        protected FieldManager FieldManager { get; set; } = default!;

        [Inject]
        protected NavigationManager NavigationManager { get; set; } = default!;

        [Inject]
        protected ProgramGetter ProgramGetter { get; set; } = default!;

        [Inject]
        protected ProgramSetter ProgramSetter { get; set; } = default!;

        [Inject]
        protected SourceHelper SourceHelper { get; set; } = default!;

        [Inject]
        protected VersionManager VersionManager { get; set; } = default!;


        public async Task Delete() {
            Layout.RemoveDirty();
            _ = await ProgramSetter.DeleteProgram(ProgramItem.Id);
            await Layout.Log(CategoryType.Program, FieldType.Technical, ProgramItem, "Deletion");
            NavigationManager.NavigateTo("/programs");
        }

        public async Task Save() {
            Layout.RemoveDirty();
            _ = await ProgramSetter.SetProgram(ProgramItem);
            await Layout.Log(CategoryType.Program, FieldType.Technical, ProgramItem);
            await Layout.AddMessage("Program saved successfully.");
        }

        public async Task CopyFromProduction() {
            if (ProgramItem.Source.EndsWith("!")) {
                await Layout.AddMessage("You are in a test environment -- this is not available in this environment.");
                return;
            }
            var productionSource = ProgramItem.Source.Trim('!') + "-";
            var testSource = ProgramItem.Source.Trim('!') + "!-";
            var productionProgramItem = await ProgramGetter.GetProgram(ProgramItem.Id.Replace(testSource, productionSource));
            if (productionProgramItem == null || string.IsNullOrWhiteSpace(productionProgramItem.Id)) {
                await Layout.AddMessage("No corresponding program found in production.");
                return;
            }
            var newProgram = await VersionManager.CopyProgramFromProduction(productionProgramItem);
            await Layout.Log(CategoryType.Program, FieldType.Technical, newProgram, "Copied from Production");
            if (ProgramItem.Id == newProgram.Id) {
                ProgramItem = newProgram;
            }
            await Layout.AddMessage("Program copied from production to test successfully.");
        }

        public async Task TransferToProduction() {
            if (ProgramItem.Source.EndsWith("!")) {
                await Layout.AddMessage("You are in a test environment -- this is not available in this environment.");
                return;
            }
            var productionSource = ProgramItem.Source.Trim('!') + "-";
            var testSource = ProgramItem.Source.Trim('!') + "!-";
            var testProgramItem = await ProgramGetter.GetProgram(ProgramItem.Id.Replace(productionSource, testSource));
            if (testProgramItem == null || string.IsNullOrWhiteSpace(testProgramItem.Id)) {
                await Layout.AddMessage("No corresponding program found in test.");
                return;
            }
            var newProgram = await VersionManager.TransferProgramToProduction(testProgramItem);
            await Layout.Log(CategoryType.Program, FieldType.Technical, newProgram, "Transferred to Production");
            if (ProgramItem.Id == newProgram.Id) {
                ProgramItem = newProgram;
            }
            await Layout.AddMessage("Program transferred from test to production successfully.");
        }

        protected override async Task OnInitializedAsync() {
            var sourceCode = await Layout.CheckSource();
            HasTest = await SourceHelper.DoesSourceHaveTest(sourceCode);
            var id = await Layout.GetCachedId();
            ProgramItem = await ProgramGetter.GetProgram(id);
            FieldItems = await FieldManager.GetMergedFieldItems(sourceCode, new ProgramGroup(), FieldType.Technical);
            var sidebar = await SourceHelper.DoesSourceUseItem(sourceCode, CategoryType.Credential) ? SidebarEnum.ProgramWithCredential : SidebarEnum.Program;
            Layout.SetSidebar(sidebar, ProgramItem.Title);
            await base.OnInitializedAsync();
        }
    }
}