using ProgramInformationV2.Data.Uploads;
using ProgramInformationV2.Search.Getters;
using ProgramInformationV2.Search.Models;
using ProgramInformationV2.Search.Setters;

namespace ProgramInformationV2.Data.Versioning {
    public class VersionManager(UploadStorage uploadStorage, ProgramSetter programSetter, ProgramGetter programGetter, CourseSetter courseSetter, CourseGetter courseGetter, RequirementSetSetter requirementSetSetter, RequirementSetGetter requirementSetGetter) {
        private readonly UploadStorage _uploadStorage = uploadStorage;
        private readonly ProgramSetter _programSetter = programSetter;
        private readonly ProgramGetter _programGetter = programGetter;
        private readonly CourseSetter _courseSetter = courseSetter;
        private readonly CourseGetter _courseGetter = courseGetter;
        private readonly RequirementSetSetter _requirementSetSetter = requirementSetSetter;
        private readonly RequirementSetGetter _requirementSetGetter = requirementSetGetter;

        public async Task<Program> CopyProgramFromProduction(Program program) {
            var productionSource = program.Source.Trim('!') + "-";
            var testSource = productionSource + "!-";
            program.ConvertToTest();
            program.SummaryImageUrl = await _uploadStorage.CopyImage(program?.SummaryImageUrl, program?.Source);
            program.DetailImageUrl = await _uploadStorage.CopyImage(program?.DetailImageUrl, program?.Source);
            program.ImageSecondaryUrl = await _uploadStorage.CopyImage(program?.ImageSecondaryUrl, program?.Source);
            foreach (var credential in program?.Credentials ?? []) {
                credential.ConvertToTest();
                credential.ImageUrl = await _uploadStorage.CopyImage(credential?.ImageUrl, program?.Source);
                credential.DetailImageUrl = await _uploadStorage.CopyImage(credential?.DetailImageUrl, program?.Source);
                credential.ImageSecondaryUrl = await _uploadStorage.CopyImage(credential?.ImageSecondaryUrl, program?.Source);
                var newRequirementSetIds = new List<string>();
                foreach (var requirementSetId in credential?.RequirementSetIds ?? []) {
                    newRequirementSetIds.Add(requirementSetId.Replace(productionSource, testSource));
                }
                credential.RequirementSetIds = newRequirementSetIds;
            }
            program.Prepare();
            _ = await _programSetter.SetProgram(program);
            return program ?? new Program();
        }

        public async Task<Course> CopyCourseFromProduction(Course course) {
            course.ConvertToTest();
            course.SummaryImageUrl = await _uploadStorage.CopyImage(course?.SummaryImageUrl, course?.Source);
            course.DetailImageUrl = await _uploadStorage.CopyImage(course?.DetailImageUrl, course?.Source);
            course.ImageSecondaryUrl = await _uploadStorage.CopyImage(course?.ImageSecondaryUrl, course?.Source);
            foreach (var section in course?.Sections ?? []) {
                section.ConvertToTest();
            }
            course.Prepare();
            _ = await _courseSetter.SetCourse(course);
            return course ?? new Course();
        }

        public async Task<RequirementSet> CopyRequirementSetFromProduction(RequirementSet requirementSet) {
            requirementSet.ConvertToTest();
            requirementSet.Prepare();
            _ = await _requirementSetSetter.SetRequirementSet(requirementSet);
            return requirementSet ?? new RequirementSet();
        }

        public async Task<int> CopyAllProgramsFromProduction(string source) {
            var programList = await _programGetter.GetAllProgramsBySource(source, "", "");
            var count = 0;
            foreach (var programGenericItem in programList) {
                var program = await _programGetter.GetProgram(programGenericItem.Id);
                if (program != null) {
                    await CopyProgramFromProduction(program);
                    count++;
                }
            }
            return count;
        }

        public async Task<int> CopyAllCoursesFromProduction(string source) {
            var courseList = await _courseGetter.GetAllCoursesBySource(source, "");
            var count = 0;
            foreach (var courseGenericItem in courseList) {
                var course = await _courseGetter.GetCourse(courseGenericItem.Id);
                if (course != null) {
                    await CopyCourseFromProduction(course);
                    count++;
                }
            }
            return count;
        }

        public async Task<int> CopyAllRequirementSetsFromProduction(string source) {
            var requirementSetList = await _requirementSetGetter.GetAllRequirementSetsBySource(source, "");
            var count = 0;
            foreach (var requirementSetGenericItem in requirementSetList) {
                var requirementSet = await _requirementSetGetter.GetRequirementSet(requirementSetGenericItem.Id);
                if (requirementSet != null) {
                    await CopyRequirementSetFromProduction(requirementSet);
                    count++;
                }
            }
            return count;
        }

        public async Task<int> TransferAllProgramsToProduction(string source) {
            var testSource = source.Trim('!') + "!";
            var programList = await _programGetter.GetAllProgramsBySource(testSource, "", "");
            var count = 0;
            foreach (var programGenericItem in programList) {
                var program = await _programGetter.GetProgram(programGenericItem.Id);
                if (program != null) {
                    await TransferProgramToProduction(program);
                    count++;
                }
            }
            return count;
        }

        public async Task<int> TransferAllCoursesToProduction(string source) {
            var testSource = source.Trim('!') + "!";
            var courseList = await _courseGetter.GetAllCoursesBySource(testSource, "");
            var count = 0;
            foreach (var courseGenericItem in courseList) {
                var course = await _courseGetter.GetCourse(courseGenericItem.Id);
                if (course != null) {
                    await TransferCourseToProduction(course);
                    count++;
                }
            }
            return count;
        }

        public async Task<int> TransferAllRequirementSetsToProduction(string source) {
            var testSource = source.Trim('!') + "!";
            var requirementSetList = await _requirementSetGetter.GetAllRequirementSetsBySource(testSource, "");
            var count = 0;
            foreach (var requirementSetGenericItem in requirementSetList) {
                var requirementSet = await _requirementSetGetter.GetRequirementSet(requirementSetGenericItem.Id);
                if (requirementSet != null) {
                    await TransferRequirementSetToProduction(requirementSet);
                    count++;
                }
            }
            return count;
        }

        public async Task<Program> TransferProgramToProduction(Program program) {
            var productionSource = program.Source.Trim('!') + "-";
            var testSource = program.Source.Trim('!') + "!-";
            program.ConvertToProduction();
            program.SummaryImageUrl = await _uploadStorage.CopyImage(program?.SummaryImageUrl, program?.Source);
            program.DetailImageUrl = await _uploadStorage.CopyImage(program?.DetailImageUrl, program?.Source);
            program.ImageSecondaryUrl = await _uploadStorage.CopyImage(program?.ImageSecondaryUrl, program?.Source);
            foreach (var credential in program?.Credentials ?? []) {
                credential.ConvertToProduction();
                credential.ImageUrl = await _uploadStorage.CopyImage(credential?.ImageUrl, program?.Source);
                credential.DetailImageUrl = await _uploadStorage.CopyImage(credential?.DetailImageUrl, program?.Source);
                credential.ImageSecondaryUrl = await _uploadStorage.CopyImage(credential?.ImageSecondaryUrl, program?.Source);
                var newRequirementSetIds = new List<string>();
                foreach (var requirementSetId in credential?.RequirementSetIds ?? []) {
                    newRequirementSetIds.Add(requirementSetId.Replace(testSource, productionSource));
                }
                credential.RequirementSetIds = newRequirementSetIds;
            }
            program.Prepare();
            _ = await _programSetter.SetProgram(program);
            return program ?? new Program();
        }

        public async Task<Course> TransferCourseToProduction(Course course) {
            course.ConvertToProduction();
            course.SummaryImageUrl = await _uploadStorage.CopyImage(course?.SummaryImageUrl, course?.Source);
            course.DetailImageUrl = await _uploadStorage.CopyImage(course?.DetailImageUrl, course?.Source);
            course.ImageSecondaryUrl = await _uploadStorage.CopyImage(course?.ImageSecondaryUrl, course?.Source);
            foreach (var section in course?.Sections ?? []) {
                section.ConvertToProduction();
            }
            course.Prepare();
            _ = await _courseSetter.SetCourse(course);
            return course ?? new Course();
        }

        public async Task<RequirementSet> TransferRequirementSetToProduction(RequirementSet requirementSet) {
            requirementSet.ConvertToProduction();
            requirementSet.Prepare();
            _ = await _requirementSetSetter.SetRequirementSet(requirementSet);
            return requirementSet ?? new RequirementSet();
        }
    }
}
