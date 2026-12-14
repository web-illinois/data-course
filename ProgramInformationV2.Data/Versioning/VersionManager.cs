using ProgramInformationV2.Data.Uploads;
using ProgramInformationV2.Search.Getters;
using ProgramInformationV2.Search.Models;
using ProgramInformationV2.Search.Setters;

namespace ProgramInformationV2.Data.Versioning {
    public class VersionManager(UploadStorage uploadStorage, ProgramSetter programSetter, ProgramGetter programGetter) {
        private readonly UploadStorage _uploadStorage = uploadStorage;
        private readonly ProgramSetter _programSetter = programSetter;
        private readonly ProgramGetter _programGetter = programGetter;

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

    }
}
