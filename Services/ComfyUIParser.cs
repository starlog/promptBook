using Newtonsoft.Json.Linq;
using System.Text.RegularExpressions;

namespace PromptBook.Services
{
    internal class ComfyUIData
    {
        public string ModelName { get; set; } = string.Empty;
        public string Prompt { get; set; } = string.Empty;
        public string Seed { get; set; } = string.Empty;
        public string Sampler { get; set; } = string.Empty;
        public string Scheduler { get; set; } = string.Empty;
    }

    internal class ComfyUIParser
    {
        private static JObject? _rootJson;

        private static readonly HashSet<string> SwitchClassTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "easy anythingIndexSwitch",
            "AnythingSwitch",
            "SwitchAny"
        };

        private static readonly string[] SamplerClassTypes = new[]
        {
            "KSampler",
            "KSamplerAdvanced",
            "SamplerCustomAdvanced",
            "SamplerCustom"
        };

        public static ComfyUIData Parse(string json)
        {
            var result = new ComfyUIData();

            _rootJson = JObject.Parse(json);

            JToken? samplerNode = null;
            string? samplerType = null;

            foreach (var classType in SamplerClassTypes)
            {
                samplerNode = FindNodeByClassType(classType);
                if (samplerNode != null)
                {
                    samplerType = classType;
                    break;
                }
            }

            if (samplerNode == null) return result;

            var inputs = samplerNode["inputs"];
            if (inputs == null) return result;

            if (samplerType == "KSampler" || samplerType == "KSamplerAdvanced")
            {
                result = ExtractFromKSampler(inputs, result);
            }
            else if (samplerType == "SamplerCustomAdvanced" || samplerType == "SamplerCustom")
            {
                result = ExtractFromSamplerCustomAdvanced(inputs, result);
            }

            return result;
        }

        private static ComfyUIData ExtractFromKSampler(JToken inputs, ComfyUIData result)
        {
            result.Seed = ResolveValue(inputs["seed"], "seed", "noise_seed")?.ToString() ?? "";
            result.Sampler = ResolveValue(inputs["sampler_name"], "sampler_name", "sampler")?.ToString() ?? "";
            result.Scheduler = ResolveValue(inputs["scheduler"], "scheduler")?.ToString() ?? "";
            result.ModelName = ResolveValue(inputs["model"], "unet_name", "ckpt_name")?.ToString() ?? "";
            result.Prompt = ResolveValue(inputs["positive"], "text", "prompt", "string", "t5xxl", "clip_l")?.ToString() ?? "";
            result.Prompt = Regex.Replace(result.Prompt, "\n", Environment.NewLine);
            return result;
        }

        private static ComfyUIData ExtractFromSamplerCustomAdvanced(JToken inputs, ComfyUIData result)
        {
            result.Seed = ResolveValue(inputs["noise"], "noise_seed", "seed")?.ToString() ?? "";
            result.Sampler = ResolveValue(inputs["sampler"], "sampler_name", "sampler")?.ToString() ?? "";
            result.Scheduler = ResolveValue(inputs["sigmas"], "scheduler")?.ToString() ?? "";
            result.ModelName = ResolveValue(inputs["guider"], "unet_name", "ckpt_name")?.ToString() ?? "";
            result.Prompt = ResolveValue(inputs["guider"], "text", "t5xxl", "clip_l", "prompt", "string")?.ToString() ?? "";
            result.Prompt = Regex.Replace(result.Prompt, "\n", Environment.NewLine);
            return result;
        }

        private static JToken? FindNodeByClassType(string classType)
        {
            if (_rootJson == null) return null;

            foreach (var node in _rootJson.Properties())
            {
                var nodeObj = node.Value as JObject;
                if (nodeObj?["class_type"]?.ToString() == classType)
                {
                    return nodeObj;
                }
            }
            return null;
        }

        private static JObject? GetNodeById(string nodeId)
        {
            if (_rootJson == null) return null;
            return _rootJson[nodeId] as JObject;
        }

        private static object? ResolveValue(JToken? token, params string[] targetPropertyNames)
        {
            if (token == null) return null;

            if (token.Type == JTokenType.Integer || token.Type == JTokenType.Float)
            {
                return token.Value<object>();
            }

            if (token.Type == JTokenType.String)
            {
                return token.Value<string>();
            }

            if (token.Type == JTokenType.Array)
            {
                var arr = token as JArray;
                if (arr != null && arr.Count >= 1)
                {
                    var nodeId = arr[0]?.ToString();
                    if (!string.IsNullOrEmpty(nodeId))
                    {
                        return TraverseNode(nodeId, targetPropertyNames, new HashSet<string>());
                    }
                }
            }

            return null;
        }

        private static int? ResolveIntValue(JToken? token, HashSet<string> visited)
        {
            if (token == null) return null;

            if (token.Type == JTokenType.Integer)
            {
                return token.Value<int>();
            }

            if (token.Type == JTokenType.Array)
            {
                var arr = token as JArray;
                if (arr != null && arr.Count >= 1)
                {
                    var nodeId = arr[0]?.ToString();
                    if (!string.IsNullOrEmpty(nodeId) && !visited.Contains(nodeId))
                    {
                        visited.Add(nodeId);
                        var node = GetNodeById(nodeId);
                        if (node != null)
                        {
                            var inputs = node["inputs"] as JObject;
                            if (inputs != null)
                            {
                                var valueProp = inputs["value"];
                                if (valueProp != null && valueProp.Type == JTokenType.Integer)
                                {
                                    return valueProp.Value<int>();
                                }
                            }
                        }
                    }
                }
            }

            return null;
        }

        private static bool IsSwitchNode(JObject node)
        {
            var classType = node["class_type"]?.ToString();
            if (string.IsNullOrEmpty(classType)) return false;

            return SwitchClassTypes.Contains(classType) ||
                   classType.ToLower().Contains("switch");
        }

        private static object? HandleSwitchNode(JObject node, string[] targetPropertyNames, HashSet<string> visited)
        {
            var inputs = node["inputs"] as JObject;
            if (inputs == null) return null;

            var indexToken = inputs["index"];
            int index = ResolveIntValue(indexToken, new HashSet<string>(visited)) ?? 0;

            var valueKey = $"value{index}";
            var valueToken = inputs[valueKey];

            if (valueToken == null)
            {
                valueToken = inputs["value0"] ?? inputs["value"];
            }

            if (valueToken != null)
            {
                if (valueToken.Type == JTokenType.String)
                {
                    return valueToken.Value<string>();
                }
                if (valueToken.Type == JTokenType.Integer)
                {
                    return valueToken.Value<long>().ToString();
                }

                if (valueToken.Type == JTokenType.Array)
                {
                    var arr = valueToken as JArray;
                    if (arr != null && arr.Count >= 1)
                    {
                        var refNodeId = arr[0]?.ToString();
                        if (!string.IsNullOrEmpty(refNodeId))
                        {
                            return TraverseNode(refNodeId, targetPropertyNames, visited);
                        }
                    }
                }
            }

            return null;
        }

        private static object? TraverseNode(string nodeId, string[] targetPropertyNames, HashSet<string> visited)
        {
            if (visited.Contains(nodeId)) return null;
            visited.Add(nodeId);

            var node = GetNodeById(nodeId);
            if (node == null) return null;

            if (IsSwitchNode(node))
            {
                return HandleSwitchNode(node, targetPropertyNames, visited);
            }

            var inputs = node["inputs"] as JObject;
            if (inputs == null) return null;

            foreach (var propName in targetPropertyNames)
            {
                var prop = inputs[propName];
                if (prop != null)
                {
                    if (prop.Type == JTokenType.String)
                    {
                        return prop.Value<string>();
                    }
                    if (prop.Type == JTokenType.Integer)
                    {
                        return prop.Value<long>().ToString();
                    }
                    if (prop.Type == JTokenType.Float)
                    {
                        return prop.Value<double>().ToString();
                    }

                    if (prop.Type == JTokenType.Array)
                    {
                        var arr = prop as JArray;
                        if (arr != null && arr.Count >= 1)
                        {
                            var refNodeId = arr[0]?.ToString();
                            if (!string.IsNullOrEmpty(refNodeId))
                            {
                                var result = TraverseNode(refNodeId, targetPropertyNames, visited);
                                if (result != null) return result;
                            }
                        }
                    }
                }
            }

            foreach (var prop in inputs.Properties())
            {
                if (prop.Value.Type == JTokenType.Array)
                {
                    var arr = prop.Value as JArray;
                    if (arr != null && arr.Count >= 1)
                    {
                        var refNodeId = arr[0]?.ToString();
                        if (!string.IsNullOrEmpty(refNodeId))
                        {
                            var result = TraverseNode(refNodeId, targetPropertyNames, visited);
                            if (result != null) return result;
                        }
                    }
                }
            }

            return null;
        }
    }
}
