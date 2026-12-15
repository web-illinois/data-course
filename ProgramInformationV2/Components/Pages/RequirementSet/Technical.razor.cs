using Microsoft.AspNetCore.Components;
using ProgramInformationV2.Components.Layout;
using ProgramInformationV2.Data.DataHelpers;
using ProgramInformationV2.Data.DataModels;
using ProgramInformationV2.Data.FieldList;
using ProgramInformationV2.Data.PageList;
using ProgramInformationV2.Data.Versioning;
using ProgramInformationV2.Search.Getters;
using ProgramInformationV2.Search.Models;
using ProgramInformationV2.Search.Setters;

namespace ProgramInformationV2.Components.Pages.RequirementSet {

    public partial class Technical {
        public bool HasTest { get; set; }

        public IEnumerable<GenericItem> CredentialsUsingRequirementSet = default!;
        public IEnumerable<FieldItem> FieldItems { get; set; } = default!;

        [CascadingParameter]
        public SidebarLayout Layout { get; set; } = default!;

        public string QuickLinkUrl { get; set; } = "";
        public ProgramInformationV2.Search.Models.RequirementSet RequirementSetItem { get; set; } = default!;

        [Inject]
        protected CredentialGetter CredentialGetter { get; set; } = default!;

        [Inject]
        protected FieldManager FieldManager { get; set; } = default!;

        [Inject]
        protected NavigationManager NavigationManager { get; set; } = default!;

        [Inject]
        protected ProgramGetter ProgramGetter { get; set; } = default!;

        [Inject]
        protected RequirementSetGetter RequirementSetGetter { get; set; } = default!;

        [Inject]
        protected RequirementSetSetter RequirementSetSetter { get; set; } = default!;

        [Inject]
        protected SourceHelper SourceHelper { get; set; } = default!;

        [Inject]
        protected VersionManager VersionManager { get; set; } = default!;

        public async Task Delete() {
            Layout.RemoveDirty();
            _ = await RequirementSetSetter.DeleteRequirementSet(RequirementSetItem.Id);
            await Layout.Log(CategoryType.RequirementSet, FieldType.Technical, RequirementSetItem, "Deletion");
            NavigationManager.NavigateTo("/requirementsets");
        }

        public async Task CopyFromProduction() {
            if (RequirementSetItem.Source.EndsWith("!")) {
                await Layout.AddMessage("You are in a test environment -- this is not available in this environment.");
                return;
            }
            var productionSource = RequirementSetItem.Source.Trim('!') + "-";
            var testSource = RequirementSetItem.Source.Trim('!') + "!-";
            var productionRequirementSet = await RequirementSetGetter.GetRequirementSet(RequirementSetItem.Id.Replace(testSource, productionSource));
            if (productionRequirementSet == null || string.IsNullOrWhiteSpace(productionRequirementSet.Id)) {
                await Layout.AddMessage("No corresponding requirement set found in production.");
                return;
            }
            var newRequirementSet = await VersionManager.CopyRequirementSetFromProduction(productionRequirementSet);
            await Layout.Log(CategoryType.RequirementSet, FieldType.Technical, newRequirementSet, "Copied from Production");
            if (RequirementSetItem.Id == newRequirementSet.Id) {
                RequirementSetItem = newRequirementSet;
            }
            await Layout.AddMessage("Requirement set copied from production to test successfully.");
        }

        public async Task TransferToProduction() {
            if (RequirementSetItem.Source.EndsWith("!")) {
                await Layout.AddMessage("You are in a test environment -- this is not available in this environment.");
                return;
            }
            var productionSource = RequirementSetItem.Source.Trim('!') + "-";
            var testSource = RequirementSetItem.Source.Trim('!') + "!-";
            var testRequirementSet = await RequirementSetGetter.GetRequirementSet(RequirementSetItem.Id.Replace(productionSource, testSource));
            if (testRequirementSet == null || string.IsNullOrWhiteSpace(testRequirementSet.Id)) {
                await Layout.AddMessage("No corresponding requirement set found in production.");
                return;
            }
            var newRequirementSet = await VersionManager.TransferRequirementSetToProduction(testRequirementSet);
            await Layout.Log(CategoryType.RequirementSet, FieldType.Technical, newRequirementSet, "Transferred to Production");
            if (RequirementSetItem.Id == newRequirementSet.Id) {
                RequirementSetItem = newRequirementSet;
            }
            await Layout.AddMessage("Requirement set transferred from test to production successfully.");
        }

        public async Task Save() {
            Layout.RemoveDirty();
            if (RequirementSetItem.IsReused) {
                RequirementSetItem.CredentialId = "";
            } else {
                RequirementSetItem.CredentialId = CredentialsUsingRequirementSet.FirstOrDefault()?.Id ?? "";
            }
            _ = await RequirementSetSetter.SetRequirementSet(RequirementSetItem);
            await Layout.Log(CategoryType.RequirementSet, FieldType.Technical, RequirementSetItem);
            await Layout.AddMessage("Requirement Set saved successfully.");
        }

        protected override async Task OnInitializedAsync() {
            var sourceCode = await Layout.CheckSource();
            var id = await Layout.GetCachedId();
            if (string.IsNullOrWhiteSpace(id)) {
                NavigationManager.NavigateTo("/");
            }
            RequirementSetItem = await RequirementSetGetter.GetRequirementSet(id);
            CredentialsUsingRequirementSet = await CredentialGetter.GetAllCredentialsByRequirementId(id);
            HasTest = await SourceHelper.DoesSourceHaveTest(sourceCode);
            Layout.SetSidebar(SidebarEnum.RequirementSet, RequirementSetItem.InternalTitle);
            FieldItems = await FieldManager.GetMergedFieldItems(sourceCode, new RequirementSetGroup(), FieldType.General);
            QuickLinkUrl = await Layout.GetCachedQuickLink();
            await base.OnInitializedAsync();
        }
    }
}