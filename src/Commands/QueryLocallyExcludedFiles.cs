using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace SourceGit.Commands
{
    /// <summary>
    ///     Untracked files matched by the patterns SourceGit wrote into `.git/info/exclude`,
    ///     i.e. the lines that follow a `# added on ...` comment (until the next blank or comment line).
    /// </summary>
    public class QueryLocallyExcludedFiles : Command
    {
        public QueryLocallyExcludedFiles(string repo, string gitDir)
        {
            WorkingDirectory = repo;
            Context = repo;
            RaiseError = false;
            _excludeFile = Path.Combine(gitDir, "info", "exclude");
        }

        public async Task<List<Models.Change>> GetResultAsync()
        {
            var outs = new List<Models.Change>();
            if (!File.Exists(_excludeFile))
                return outs;

            var patterns = GetAddedPatterns(await File.ReadAllLinesAsync(_excludeFile).ConfigureAwait(false));
            if (patterns.Count == 0)
                return outs;

            var patternFile = Path.GetTempFileName();
            try
            {
                await File.WriteAllLinesAsync(patternFile, patterns).ConfigureAwait(false);

                // Only the given patterns are applied (no --exclude-standard), so other ignore rules are not listed.
                // No --directory: a folder entry ends with '/' and shows as a nameless node in the tree view.
                Args = $"ls-files -z --others --ignored --exclude-from=\"{patternFile}\"";
                var rs = await ReadToEndAsync().ConfigureAwait(false);
                if (!rs.IsSuccess)
                    return outs;

                foreach (var path in rs.StdOut.Split('\0', StringSplitOptions.RemoveEmptyEntries))
                {
                    var change = new Models.Change() { Path = path };
                    change.Set(Models.ChangeState.None, Models.ChangeState.Ignored);
                    outs.Add(change);
                }
            }
            finally
            {
                File.Delete(patternFile);
            }

            return outs;
        }

        public static List<string> GetAddedPatterns(IEnumerable<string> lines)
        {
            var patterns = new List<string>();
            var inBlock = false;
            foreach (var line in lines)
            {
                if (line.StartsWith("# added on", StringComparison.Ordinal))
                    inBlock = true;
                else if (line.Trim().Length == 0 || line.StartsWith('#'))
                    inBlock = false;
                else if (inBlock)
                    patterns.Add(line);
            }

            return patterns;
        }

        private readonly string _excludeFile;
    }
}
