using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class JsonFormatterController : ControllerBase
    {
        [HttpPost("format")]
        public IActionResult Format([FromBody] JsonRequest request)
        {
            try
            {
                var options = new JsonDocumentOptions
                {
                    AllowTrailingCommas = request.AllowTrailingCommas,
                    CommentHandling = JsonCommentHandling.Skip
                };

                using var doc = JsonDocument.Parse(request.Json, options);
                var formatted = JsonSerializer.Serialize(doc, new JsonSerializerOptions
                {
                    WriteIndented = true,
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                });

                return Ok(new { valid = true, formatted });
            }
            catch (JsonException ex)
            {
                return BadRequest(new { valid = false, error = ex.Message });
            }
        }

        [HttpPost("validate")]
        public IActionResult Validate([FromBody] JsonRequest request)
        {
            try
            {
                var options = new JsonDocumentOptions
                {
                    AllowTrailingCommas = request.AllowTrailingCommas,
                    CommentHandling = JsonCommentHandling.Skip
                };

                using var doc = JsonDocument.Parse(request.Json, options);
                var formatted = JsonSerializer.Serialize(doc, new JsonSerializerOptions
                {
                    WriteIndented = true
                });

                return Ok(new
                {
                    valid = true,
                    formatted,
                    stats = new
                    {
                        elementCount = CountElements(doc.RootElement),
                        size = request.Json.Length,
                        formattedSize = formatted.Length
                    }
                });
            }
            catch (JsonException ex)
            {
                return BadRequest(new
                {
                    valid = false,
                    error = ex.Message,
                    line = ex.LineNumber,
                    position = ex.BytePositionInLine
                });
            }
        }

        [HttpPost("minify")]
        public IActionResult Minify([FromBody] JsonRequest request)
        {
            try
            {
                using var doc = JsonDocument.Parse(request.Json);
                var minified = JsonSerializer.Serialize(doc, new JsonSerializerOptions
                {
                    WriteIndented = false
                });

                return Ok(new
                {
                    valid = true,
                    formatted = minified,
                    stats = new
                    {
                        originalSize = request.Json.Length,
                        minifiedSize = minified.Length,
                        savings = request.Json.Length - minified.Length,
                        savingsPercent = Math.Round((1 - (double)minified.Length / request.Json.Length) * 100, 2)
                    }
                });
            }
            catch (JsonException ex)
            {
                return BadRequest(new { valid = false, error = ex.Message });
            }
        }

        [HttpPost("sort")]
        public IActionResult Sort([FromBody] JsonRequest request)
        {
            try
            {
                var node = JsonNode.Parse(request.Json);
                if (node == null)
                {
                    return BadRequest(new { valid = false, error = "Invalid JSON: null node." });
                }
                var sorted = SortJson(node);
                var formatted = sorted?.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) ?? string.Empty;

                return Ok(new { valid = true, formatted });
            }
            catch (JsonException ex)
            {
                return BadRequest(new { valid = false, error = ex.Message });
            }
        }

        [HttpPost("stringify")]
        public IActionResult Stringify([FromBody] JsonStringifyRequest request)
        {
            var inputText = request.Text ?? string.Empty;
            var stringified = JsonSerializer.Serialize(inputText, new JsonSerializerOptions
            {
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });
            var lineCount = inputText.Length == 0 ? 0 : inputText.Split('\n').Length;

            return Ok(new
            {
                valid = true,
                formatted = stringified,
                stats = new
                {
                    inputSize = inputText.Length,
                    outputSize = stringified.Length,
                    lineCount
                }
            });
        }

        private int CountElements(JsonElement element)
        {
            switch (element.ValueKind)
            {
                case JsonValueKind.Object:
                    return element.EnumerateObject().Sum(p => CountElements(p.Value));
                case JsonValueKind.Array:
                    return element.EnumerateArray().Sum(e => CountElements(e));
                default:
                    return 1;
            }
        }

        private JsonNode? SortJson(JsonNode? node)
        {
            if (node == null) return null;

            if (node is JsonObject obj)
            {
                var sortedObj = new JsonObject();
                foreach (var prop in obj.OrderBy(p => p.Key))
                {
                    sortedObj[prop.Key] = SortJson(prop.Value?.DeepClone());
                }
                return sortedObj;
            }
            else if (node is JsonArray arr)
            {
                var sortedArr = new JsonArray();
                foreach (var item in arr)
                {
                    sortedArr.Add(SortJson(item?.DeepClone()));
                }
                return sortedArr;
            }

            return node.DeepClone();
        }
    }

    public class JsonRequest
    {
        public string Json { get; set; } = "";
        public int IndentSize { get; set; } = 2;
        public bool AllowTrailingCommas { get; set; } = false;
    }

    public class JsonStringifyRequest
    {
        public string Text { get; set; } = "";
    }
}
