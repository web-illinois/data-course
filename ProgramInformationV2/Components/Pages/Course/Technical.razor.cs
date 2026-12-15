using Microsoft.AspNetCore.Components;
using ProgramInformationV2.Components.Layout;
using ProgramInformationV2.Data.DataHelpers;
using ProgramInformationV2.Data.DataModels;
using ProgramInformationV2.Data.FieldList;
using ProgramInformationV2.Data.PageList;
using ProgramInformationV2.Data.Versioning;
using ProgramInformationV2.Search.Getters;
using ProgramInformationV2.Search.Setters;

namespace ProgramInformationV2.Components.Pages.Course {

    public partial class Technical {
        public bool HasTest { get; set; }

        public ProgramInformationV2.Search.Models.Course CourseItem { get; set; } = default!;
        public IEnumerable<FieldItem> FieldItems { get; set; } = default!;

        [CascadingParameter]
        public SidebarLayout Layout { get; set; } = default!;

        public string QuickLinkUrl { get; set; } = "";

        [Inject]
        protected CourseGetter CourseGetter { get; set; } = default!;

        [Inject]
        protected CourseSetter CourseSetter { get; set; } = default!;

        [Inject]
        protected FieldManager FieldManager { get; set; } = default!;

        [Inject]
        protected NavigationManager NavigationManager { get; set; } = default!;

        [Inject]
        protected SourceHelper SourceHelper { get; set; } = default!;

        [Inject]
        protected VersionManager VersionManager { get; set; } = default!;

        public async Task Delete() {
            Layout.RemoveDirty();
            _ = await CourseSetter.DeleteCourse(CourseItem.Id);
            await Layout.Log(CategoryType.Course, FieldType.Technical, CourseItem, "Deletion");
            NavigationManager.NavigateTo("/courses");
        }

        public async Task Save() {
            Layout.RemoveDirty();
            _ = await CourseSetter.SetCourse(CourseItem);
            await Layout.Log(CategoryType.Course, FieldType.Technical, CourseItem);
            await Layout.AddMessage("Course saved successfully.");
        }

        public async Task CopyFromProduction() {
            if (CourseItem.Source.EndsWith("!")) {
                await Layout.AddMessage("You are in a test environment -- this is not available in this environment.");
                return;
            }
            var productionSource = CourseItem.Source.Trim('!') + "-";
            var testSource = CourseItem.Source.Trim('!') + "!-";
            var productionCourse = await CourseGetter.GetCourse(CourseItem.Id.Replace(testSource, productionSource));
            if (productionCourse == null || string.IsNullOrWhiteSpace(productionCourse.Id)) {
                await Layout.AddMessage("No corresponding course found in production.");
                return;
            }
            var newCourse = await VersionManager.CopyCourseFromProduction(productionCourse);
            await Layout.Log(CategoryType.Course, FieldType.Technical, newCourse, "Copied from Production");
            if (CourseItem.Id == newCourse.Id) {
                CourseItem = newCourse;
            }
            await Layout.AddMessage("Course copied from production to test successfully.");
        }

        public async Task TransferToProduction() {
            if (CourseItem.Source.EndsWith("!")) {
                await Layout.AddMessage("You are in a test environment -- this is not available in this environment.");
                return;
            }
            var productionSource = CourseItem.Source.Trim('!') + "-";
            var testSource = CourseItem.Source.Trim('!') + "!-";
            var testCourse = await CourseGetter.GetCourse(CourseItem.Id.Replace(productionSource, testSource));
            if (testCourse == null || string.IsNullOrWhiteSpace(testCourse.Id)) {
                await Layout.AddMessage("No corresponding course found in test.");
                return;
            }
            var newCourse = await VersionManager.TransferCourseToProduction(testCourse);
            await Layout.Log(CategoryType.Course, FieldType.Technical, newCourse, "Transferred to Production");
            if (CourseItem.Id == newCourse.Id) {
                CourseItem = newCourse;
            }
            await Layout.AddMessage("Course transferred from test to production successfully.");
        }
        protected override async Task OnInitializedAsync() {
            var sourceCode = await Layout.CheckSource();
            var id = await Layout.GetCachedId();
            if (string.IsNullOrWhiteSpace(id)) {
                NavigationManager.NavigateTo("/");
            }
            HasTest = await SourceHelper.DoesSourceHaveTest(sourceCode);
            CourseItem = await CourseGetter.GetCourse(id);
            FieldItems = await FieldManager.GetMergedFieldItems(sourceCode, new CourseGroup(), FieldType.Technical);
            var sidebar = await SourceHelper.DoesSourceUseItem(sourceCode, CategoryType.Section) ? SidebarEnum.CourseWithSection : SidebarEnum.Course;
            Layout.SetSidebar(sidebar, CourseItem.Title);
            QuickLinkUrl = await Layout.GetCachedQuickLink();
            await base.OnInitializedAsync();
        }
    }
}