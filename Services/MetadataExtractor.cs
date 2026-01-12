using MetadataExtractor;
using Newtonsoft.Json.Linq;
using PromptBook.Models;
using System.Text.RegularExpressions;

namespace PromptBook.Services
{
    public class MetadataExtractorService
    {
        public PromptRecord ExtractFromImage(string filePath)
        {
            var record = new PromptRecord
            {
                OriginalFileName = Path.GetFileName(filePath),
                CreatedAt = DateTime.Now
            };

            try
            {
                var directories = ImageMetadataReader.ReadMetadata(filePath);
                record = AnalyzeMetadata(directories, record);
                record.Thumbnail = CreateThumbnail(filePath);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error extracting metadata: {ex.Message}");
            }

            return record;
        }

        private PromptRecord AnalyzeMetadata(IReadOnlyList<MetadataExtractor.Directory> directories, PromptRecord record)
        {
            foreach (var directory in directories)
            {
                if (directory.Name == "PNG-tEXt")
                {
                    foreach (var tag in directory.Tags)
                    {
                        if (tag.Name == "Textual Data" && tag.Description != null)
                        {
                            if (tag.Description.StartsWith("prompt"))
                            {
                                try
                                {
                                    var json = JObject.Parse(tag.Description.Substring(8));
                                    record.RawPromptJson = json.ToString();
                                    record = ParseComfyUIPrompt(json, record);
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine($"Error parsing prompt: {ex.Message}");
                                }
                            }
                            else if (tag.Description.StartsWith("workflow"))
                            {
                                try
                                {
                                    var json = JObject.Parse(tag.Description.Substring(10));
                                    record.WorkflowJson = json.ToString();
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine($"Error parsing workflow: {ex.Message}");
                                }
                            }
                            else if (tag.Description.StartsWith("parameters"))
                            {
                                record = ParseLegacyParameters(tag.Description, record);
                            }
                        }
                    }
                }
            }
            return record;
        }

        private PromptRecord ParseComfyUIPrompt(JObject json, PromptRecord record)
        {
            try
            {
                var data = ComfyUIParser.Parse(json.ToString());
                record.ModelName = data.ModelName;
                record.Prompt = data.Prompt;
                record.Seed = data.Seed;
                record.Sampler = data.Sampler;
                record.Scheduler = data.Scheduler;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in ComfyUI parser: {ex.Message}");
            }
            return record;
        }

        private PromptRecord ParseLegacyParameters(string description, PromptRecord record)
        {
            try
            {
                string promptPattern = @"parameters:([\s\S]*?)Negative prompt";
                string negativePromptPattern = @"Negative prompt:([\s\S]*?)Steps:";
                string samplerPattern = @"Sampler: ([\w\+\s]+)";
                string seedPattern = @"Seed: (\d+)";
                string modelPattern = @"Model: ([\w\d_]+)";

                string prompt = Regex.Match(description, promptPattern).Groups[1].Value.Trim();
                string negativePrompt = Regex.Match(description, negativePromptPattern).Groups[1].Value.Trim();
                string sampler = Regex.Match(description, samplerPattern).Groups[1].Value.Trim();
                string seed = Regex.Match(description, seedPattern).Groups[1].Value;
                string model = Regex.Match(description, modelPattern).Groups[1].Value.Trim();

                record.ModelName = model;
                record.Seed = seed;
                record.Sampler = sampler;
                record.Scheduler = "";
                record.Prompt = $"{prompt}{Environment.NewLine}{Environment.NewLine}Negative Prompt:{Environment.NewLine}{negativePrompt}";
                record.RawPromptJson = description;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error parsing legacy parameters: {ex.Message}");
            }
            return record;
        }

        private byte[]? CreateThumbnail(string filePath)
        {
            try
            {
                using var originalImage = Image.FromFile(filePath);
                var thumbnailSize = CalculateThumbnailSize(originalImage.Width, originalImage.Height, 450);
                using var thumbnail = originalImage.GetThumbnailImage(thumbnailSize.Width, thumbnailSize.Height, () => false, IntPtr.Zero);
                using var ms = new MemoryStream();
                thumbnail.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                return ms.ToArray();
            }
            catch
            {
                return null;
            }
        }

        private Size CalculateThumbnailSize(int originalWidth, int originalHeight, int maxSize)
        {
            double ratio = Math.Min((double)maxSize / originalWidth, (double)maxSize / originalHeight);
            return new Size((int)(originalWidth * ratio), (int)(originalHeight * ratio));
        }
    }
}
