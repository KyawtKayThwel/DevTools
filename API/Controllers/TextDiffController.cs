using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TextDiffController : ControllerBase
    {
        [HttpPost("compare")]
        public IActionResult Compare([FromBody] TextDiffRequest request)
        {
            var left = SplitLines(request.LeftText);
            var right = SplitLines(request.RightText);
            var lines = BuildDiff(left, right);

            var summary = new
            {
                added = lines.Count(l => l.Type == "added"),
                removed = lines.Count(l => l.Type == "removed"),
                unchanged = lines.Count(l => l.Type == "unchanged")
            };

            return Ok(new { lines, summary });
        }

        [HttpPost("merge")]
        public IActionResult Merge([FromBody] TextMergeRequest request)
        {
            var strategy = (request.Strategy ?? "right").Trim().ToLowerInvariant();

            var mergedText = strategy switch
            {
                "left" => request.LeftText ?? string.Empty,
                "right" => request.RightText ?? string.Empty,
                "union" => BuildUnionMerge(request.LeftText, request.RightText),
                _ => request.RightText ?? string.Empty
            };

            return Ok(new { mergedText, strategy });
        }

        private static string[] SplitLines(string? text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return Array.Empty<string>();
            }

            return text.Replace("\r\n", "\n").Split('\n');
        }

        private static string BuildUnionMerge(string? leftText, string? rightText)
        {
            var left = SplitLines(leftText);
            var right = SplitLines(rightText);
            var lines = BuildDiff(left, right);

            var mergedLines = new List<string>();
            foreach (var line in lines)
            {
                if (line.Type == "unchanged" && line.LeftText != null)
                {
                    mergedLines.Add(line.LeftText);
                }
                else if (line.Type == "removed" && line.LeftText != null)
                {
                    mergedLines.Add(line.LeftText);
                }
                else if (line.Type == "added" && line.RightText != null)
                {
                    mergedLines.Add(line.RightText);
                }
            }

            return string.Join("\n", mergedLines);
        }

        private static List<DiffLine> BuildDiff(string[] left, string[] right)
        {
            var n = left.Length;
            var m = right.Length;
            var dp = new int[n + 1, m + 1];

            for (var i = n - 1; i >= 0; i--)
            {
                for (var j = m - 1; j >= 0; j--)
                {
                    if (left[i] == right[j])
                    {
                        dp[i, j] = dp[i + 1, j + 1] + 1;
                    }
                    else
                    {
                        dp[i, j] = Math.Max(dp[i + 1, j], dp[i, j + 1]);
                    }
                }
            }

            var result = new List<DiffLine>();
            var li = 0;
            var ri = 0;

            while (li < n && ri < m)
            {
                if (left[li] == right[ri])
                {
                    result.Add(new DiffLine
                    {
                        Type = "unchanged",
                        LeftLine = li + 1,
                        RightLine = ri + 1,
                        LeftText = left[li],
                        RightText = right[ri]
                    });
                    li++;
                    ri++;
                }
                else if (dp[li + 1, ri] >= dp[li, ri + 1])
                {
                    result.Add(new DiffLine
                    {
                        Type = "removed",
                        LeftLine = li + 1,
                        LeftText = left[li],
                        RightLine = null,
                        RightText = null
                    });
                    li++;
                }
                else
                {
                    result.Add(new DiffLine
                    {
                        Type = "added",
                        RightLine = ri + 1,
                        RightText = right[ri],
                        LeftLine = null,
                        LeftText = null
                    });
                    ri++;
                }
            }

            while (li < n)
            {
                result.Add(new DiffLine
                {
                    Type = "removed",
                    LeftLine = li + 1,
                    LeftText = left[li],
                    RightLine = null,
                    RightText = null
                });
                li++;
            }

            while (ri < m)
            {
                result.Add(new DiffLine
                {
                    Type = "added",
                    RightLine = ri + 1,
                    RightText = right[ri],
                    LeftLine = null,
                    LeftText = null
                });
                ri++;
            }

            return result;
        }
    }

    public class TextDiffRequest
    {
        public string LeftText { get; set; } = string.Empty;
        public string RightText { get; set; } = string.Empty;
    }

    public class TextMergeRequest
    {
        public string LeftText { get; set; } = string.Empty;
        public string RightText { get; set; } = string.Empty;
        public string Strategy { get; set; } = "right";
    }

    public class DiffLine
    {
        public string Type { get; set; } = string.Empty;
        public int? LeftLine { get; set; }
        public int? RightLine { get; set; }
        public string? LeftText { get; set; }
        public string? RightText { get; set; }
    }
}
