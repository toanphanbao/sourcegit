using System;
using System.Collections.Generic;
using System.Globalization;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Threading.Tasks;

namespace SourceGit.ViewModels
{
    public class AddToIgnore : Popup
    {
        public List<Models.GitIgnoreFile> StorageFiles
        {
            get;
        }

        [Required(ErrorMessage = "Ignore pattern is required!")]
        public string Pattern
        {
            get => _pattern;
            set => SetProperty(ref _pattern, value, true);
        }

        [Required(ErrorMessage = "Storage file is required!!!")]
        public Models.GitIgnoreFile SelectedStorageFile
        {
            get => _selectedStorageFile;
            set
            {
                if (SetProperty(ref _selectedStorageFile, value, true))
                    Pattern = value.Pattern;
            }
        }

        public AddToIgnore(Repository repo, string pattern)
        {
            _repo = repo;
            _pattern = pattern;

            StorageFiles = Models.GitIgnoreFile.GetSupported(repo.FullPath, repo.GitDir, pattern);
            SelectedStorageFile = StorageFiles[0];
        }

        public override async Task<bool> Sure()
        {
            using var lockWatcher = _repo.LockWatcher();
            ProgressDescription = "Adding Ignored File(s) ...";

            var file = _selectedStorageFile.FullPath;
            var comment = $"# added on {DateTime.Now.ToString("dd MMM yyyy HH:mm", CultureInfo.InvariantCulture)}";
            // Blank lines around the block keep lines that other tools append from joining our "# added on" block.
            string[] block = [comment, _pattern, ""];
            var org = File.Exists(file) ? await File.ReadAllTextAsync(file) : string.Empty;
            if (org.Length == 0)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file)!); // .git/info may not exist
                await File.WriteAllLinesAsync(file, block);
            }
            else if (!org.EndsWith('\n'))
            {
                // First "" ends the last existing line, second "" is the blank separator.
                await File.AppendAllLinesAsync(file, ["", "", .. block]);
            }
            else if (org.EndsWith("\n\n") || org.EndsWith("\n\r\n"))
            {
                await File.AppendAllLinesAsync(file, block); // already ends with a blank line
            }
            else
            {
                await File.AppendAllLinesAsync(file, ["", .. block]);
            }

            _repo.MarkWorkingCopyDirtyManually();
            return true;
        }

        private readonly Repository _repo;
        private string _pattern;
        private Models.GitIgnoreFile _selectedStorageFile;
    }
}
