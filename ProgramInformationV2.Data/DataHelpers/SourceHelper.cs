using Microsoft.EntityFrameworkCore;
using ProgramInformationV2.Data.DataContext;
using ProgramInformationV2.Data.DataModels;

namespace ProgramInformationV2.Data.DataHelpers {

    public class SourceHelper(ProgramRepository programRepository) {
        private readonly ProgramRepository _programRepository = programRepository;

        public async Task<string> CreateSource(string newSourceCode, string newTitle, string email) {
            if (string.IsNullOrWhiteSpace(newSourceCode) || string.IsNullOrWhiteSpace(newTitle)) {
                return "Source code and name cannot be empty";
            }
            var source = await _programRepository.ReadAsync(c => c.Sources.FirstOrDefault(s => s.Code == newSourceCode.ToLowerInvariant() || s.Title == newTitle));
            if (source != null) {
                return "Source code or name is in use";
            }
            _ = await _programRepository.CreateAsync(new Source { Code = newSourceCode.Trim().ToLowerInvariant(), CreatedByEmail = email, IsActive = true, IsTest = false, Title = newTitle });
            var newSource = await _programRepository.ReadAsync(pr => pr.Sources.FirstOrDefault(s => s.Code == newSourceCode.Trim().ToLowerInvariant()));
            if (newSource != null) {
                _ = await _programRepository.CreateAsync(new SecurityEntry { SourceId = newSource.Id, IsActive = true, IsFullAdmin = true, IsOwner = true, IsPublic = true, Email = email });
            }
            return $"Added source {newTitle} with code {newSourceCode}";
        }

        public async Task<bool> DoesSourceUseItem(string sourceCode, CategoryType categoryType) {
            var source = await _programRepository.ReadAsync(c => c.Sources.FirstOrDefault(s => s.Code == sourceCode));
            if (source == null) {
                return false;
            }
            switch (categoryType) {
                case CategoryType.Program:
                    return source.UsePrograms;

                case CategoryType.Credential:
                    return source.UseCredentials;

                case CategoryType.Course:
                    return source.UseCourses;

                case CategoryType.Section:
                    return source.UseSections;

                case CategoryType.RequirementSet:
                    return source.UseRequirementSets;
            }
            return false;
        }

        public async Task<Source> GetSource(string sourceCode) => await _programRepository.ReadAsync(c => c.Sources.FirstOrDefault(s => s.Code == sourceCode.ToLowerInvariant())) ?? new Source();

        public async Task<bool> DoesSourceHaveTest(string sourceCode) {
            var sourceCodeTest = sourceCode.ToLowerInvariant().Replace("!", "") + "!";
            return await _programRepository.ReadAsync(c => c.Sources.Any(s => s.Code == sourceCodeTest));
        }

        public async Task<bool> SaveSource(Source source) => await _programRepository.UpdateAsync(source) > 0;

        public async Task<string> GetBaseUrlFromSource(string sourceCode) {
            var source = await _programRepository.ReadAsync(c => c.Sources.FirstOrDefault(s => s.Code == sourceCode.ToLowerInvariant()));
            return source?.BaseUrl ?? "";
        }

        public async Task<bool> UseAiFromSource(string sourceCode) {
            var source = await _programRepository.ReadAsync(c => c.Sources.FirstOrDefault(s => s.Code == sourceCode.ToLowerInvariant()));
            return source?.IncludeAi ?? false;
        }

        public async Task<bool> CreateSeminarsAsSeparateCourses(string sourceCode) {
            var source = await _programRepository.ReadAsync(c => c.Sources.FirstOrDefault(s => s.Code == sourceCode.ToLowerInvariant()));
            return source?.SplitSeminarClasses ?? false;
        }

        public async Task<bool> GetStartWithSearchFromSource(string sourceCode) {
            var source = await _programRepository.ReadAsync(c => c.Sources.FirstOrDefault(s => s.Code == sourceCode.ToLowerInvariant()));
            return source?.StartWithSearch ?? true;
        }

        public async Task<int> GetSourceId(string sourceCode) {
            var source = await _programRepository.ReadAsync(c => c.Sources.FirstOrDefault(s => s.Code == sourceCode.ToLowerInvariant()));
            return source?.Id ?? 0;
        }

        public async Task<Dictionary<string, string>> GetSources(string netId) => await _programRepository.ReadAsync(c => c.SecurityEntries.Include(se => se.Source).Where(se => se.IsActive && se.Email == netId && se.Source != null).OrderBy(se => se.Source.Title).ToDictionary(se => se.Source?.Code ?? "", se2 => (se2.Source?.Title + " (" + se2.Source?.Code + "/" + se2.Source?.Id + ")") ?? ""));

        public async Task<IEnumerable<Tuple<string, string>>> GetSourcesAndOwners() => await _programRepository.ReadAsync(c => c.Sources.Where(s => s.IsActive).OrderBy(s => s.Title).Select(s => new Tuple<string, string>(s.CreatedByEmail, $"{s.Title} ({s.Code})")));

        public async Task<string> GetUrlTemplateFromSource(string sourceCode) {
            var source = await _programRepository.ReadAsync(c => c.Sources.FirstOrDefault(s => s.Code == sourceCode.ToLowerInvariant()));
            return source?.UrlTemplate ?? "";
        }

        public async Task<string> RequestAccess(string sourceCode, string email) {
            var source = await _programRepository.ReadAsync(c => c.Sources.FirstOrDefault(s => s.Code == sourceCode));
            if (source == null) {
                return "Source Code not found";
            }

            var existingItem = await _programRepository.ReadAsync(c => c.SecurityEntries.FirstOrDefault(s => s.SourceId == source.Id && s.Email == email));
            if (existingItem != null) {
                if (existingItem.IsActive) {
                    return "You already have access";
                } else {
                    return "You entry has been rejected -- please contact the owner for more information";
                }
            }

            var value = await _programRepository.CreateAsync(new SecurityEntry(email, source.Id));
            return $"Requested access to code {sourceCode}";
        }

        public async Task<string> DeleteSource(string sourceCode, string email) {
            var source = await _programRepository.ReadAsync(c => c.Sources.FirstOrDefault(s => s.Code == sourceCode));
            if (source == null) {
                return "Source Code not found";
            }
            if (source.IsTest) {
                return "Test source cannot be deleted";
            }
            _ = await _programRepository.DeleteSource(source.Id);
            return $"Code {sourceCode} has been deleted";
        }

        public async Task<bool> SaveUrlTemplate(string sourceCode, string urlTemplate) {
            var source = await _programRepository.ReadAsync(c => c.Sources.FirstOrDefault(s => s.Code == sourceCode.ToLowerInvariant()));
            if (source == null) {
                return false;
            }
            source.UrlTemplate = urlTemplate;
            var value = await _programRepository.UpdateAsync(source);
            return true;
        }
    }
}