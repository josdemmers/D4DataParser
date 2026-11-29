using D4DataParser.Entities.Json;
using D4DataParser.Mappings;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;

namespace D4DataParser.Parsers
{
    /// <summary>
    /// How a language writes an item type with its rarity, see <see cref="ParserHelpers.GetItemNameLayouts"/>.
    /// </summary>
    /// <param name="Detected">False when the layout could not be worked out, see Remark.</param>
    /// <param name="Remark">The example text the layout was read from, or the reason it was not detected.</param>
    public record ItemNameLayout(string LanguageId, bool ItemTypeFirst, bool HasSpace, bool Detected, string Remark);

    public static class ParserHelpers
    {
        public static string ApplyStringPlaceholderMappings(string description)
        {
            string descriptionClean = description;
            foreach (var placeholder in StringPlaceholderMappings.StringPlaceholder)
            {
                descriptionClean = descriptionClean.Replace(placeholder.Key, placeholder.Value);
            }

            return descriptionClean;
        }

        public static string GetGenderTag(string text)
        {
            string genderTag = string.Empty;
            if (text.Contains("["))
            {
                genderTag = text.Substring(0, text.IndexOf("]") + 1).ToLower();
            }

            return genderTag;
        }

        public static string GetGenderText(string genderTag, string text)
        {
            var match = Regex.Match(text, $@"{Regex.Escape(genderTag)}([^\[]*)", RegexOptions.IgnoreCase);
            if (match.Success)
            {
                return match.Groups[1].Value;
            }

            // Fallback: the text of the first tag, or the text itself when it has no tags.
            var firstTag = Regex.Match(text, @"\[[^\]]*\]([^\[]*)");
            return firstTag.Success ? firstTag.Groups[1].Value : text;
        }

        /// <summary>
        /// The text of the first gender tag, e.g. "Magischer" for "[ms]Magischer[fs]Magische", or the complete
        /// text when it has no gender tag.
        /// </summary>
        public static string GetGenderTextFirst(string text)
        {
            var firstTag = Regex.Match(text, @"\[[^\]]*\]([^\[]*)");
            return firstTag.Success ? firstTag.Groups[1].Value : text;
        }

        /// <summary>
        /// Works out for each language how the game writes an item type together with the rarity, to fill
        /// the "item type first" and "no space" language lists of the ItemTypeParser. The game data has no
        /// format for this, so it is read from an example: the ItemType label of ModalTradeItem.stl.json
        /// ("Legendary Helm" in enUS) is searched for the Legendary text of ItemQuality.stl.json: at the start
        /// of the example the item type comes last, at the end it comes first, and whitespace next to it means a
        /// space. Gender tags are tried one by one, e.g. "[ms]légendaire[fs]…".
        /// Languages whose files are missing, or whose rarity is not found at the start or end of the example, are returned with
        /// <see cref="ItemNameLayout.Detected"/> false and the reason in <see cref="ItemNameLayout.Remark"/>.
        /// </summary>
        public static List<ItemNameLayout> GetItemNameLayouts(string gameDataJsonPath, IEnumerable<string> languageIds)
        {
            // Usage example
            // foreach (var l in ParserHelpers.GetItemNameLayouts(gameDataJsonPath, languageManager.Languages.Select(l => l.Id)))
            //     Debug.WriteLine($"{l.LanguageId}: typeFirst={l.ItemTypeFirst}, space={l.HasSpace}, detected={l.Detected} ({l.Remark})");

            var layouts = new List<ItemNameLayout>();
            foreach (var languageId in languageIds)
            {
                string directory = Path.Combine(gameDataJsonPath, $"{languageId}_Text", "meta", "StringList");
                string? example = ReadLabelText(Path.Combine(directory, "ModalTradeItem.stl.json"), "ItemType");
                string? rarity = ReadLabelText(Path.Combine(directory, "ItemQuality.stl.json"), "Legendary");
                if (example == null || rarity == null)
                {
                    layouts.Add(new ItemNameLayout(languageId, false, true, false, "A localisation file or label is missing."));
                    continue;
                }

                // Only the rarity is searched, the example does not always use the same word as the item type file
                // (deDE "Helm" against "Kopfschutz"). The longest matching gender variant is used.
                string? rarityText = GetTagVariants(rarity)
                    .Where(v => example.Contains(v, StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(v => v.Length)
                    .FirstOrDefault();
                int rarityIndex = rarityText == null ? -1 : example.IndexOf(rarityText, StringComparison.OrdinalIgnoreCase);
                if (rarityText == null || rarityIndex < 0)
                {
                    layouts.Add(new ItemNameLayout(languageId, false, true, false, $"Rarity \"{rarity}\" not found in \"{example}\"."));
                    continue;
                }

                int rarityEnd = rarityIndex + rarityText.Length;
                bool itemTypeFirst;
                string gap;
                if (rarityIndex == 0 && rarityEnd < example.Length)
                {
                    // The rarity starts the text, the item type follows.
                    itemTypeFirst = false;
                    gap = new string(example.Skip(rarityEnd).TakeWhile(char.IsWhiteSpace).ToArray());
                }
                else if (rarityEnd == example.Length && rarityIndex > 0)
                {
                    // The rarity ends the text, the item type comes first.
                    itemTypeFirst = true;
                    gap = new string(example.Take(rarityIndex).Reverse().TakeWhile(char.IsWhiteSpace).ToArray());
                }
                else
                {
                    layouts.Add(new ItemNameLayout(languageId, false, true, false, $"Rarity is not at the start or end of \"{example}\"."));
                    continue;
                }

                layouts.Add(new ItemNameLayout(languageId, itemTypeFirst, gap.Length > 0, true, example));
            }

            return layouts;
        }

        /// <summary>
        /// The text of every gender tag in the string, or the string itself when it has no tags.
        /// </summary>
        private static List<string> GetTagVariants(string text)
        {
            var variants = Regex.Matches(text, @"\[[^\]]*\]([^\[]*)")
                .Select(m => m.Groups[1].Value)
                .Where(v => v.Length > 0)
                .Distinct()
                .ToList();

            return variants.Count > 0 ? variants : [text];
        }

        private static string? ReadLabelText(string file, string label)
        {
            if (!File.Exists(file))
            {
                return null;
            }

            var localisation = JsonSerializer.Deserialize<Localisation>(File.ReadAllText(file));
            return localisation?.ArStrings
                .FirstOrDefault(s => s.SzLabel.Equals(label, StringComparison.OrdinalIgnoreCase))?.SzText;
        }

        public static string RemoveTextStyling(string text)
        {
            string textClean = text.Replace("{b}", string.Empty);
            textClean = textClean.Replace("{/b}", string.Empty);
            textClean = textClean.Replace("{/c}", string.Empty);
            textClean = textClean.Replace("{/c }", string.Empty);
            textClean = textClean.Replace("{/c]", string.Empty);
            textClean = textClean.Replace("{c_bonus}", string.Empty);
            textClean = textClean.Replace("{c_gold}", string.Empty);
            textClean = textClean.Replace("{c_gray}", string.Empty);
            textClean = textClean.Replace("{c_important}", string.Empty);
            textClean = textClean.Replace("{/c_important}", string.Empty);
            textClean = textClean.Replace("{c_label}", string.Empty);
            textClean = textClean.Replace("{c_legendary}", string.Empty);
            textClean = textClean.Replace("{c_magic}", string.Empty);
            textClean = textClean.Replace("{c_mythic}", string.Empty);
            textClean = textClean.Replace("{/c_mythic}", string.Empty);
            textClean = textClean.Replace("{c_number}", string.Empty);
            textClean = textClean.Replace("{c_Number}", string.Empty);
            textClean = textClean.Replace("{c_random}", string.Empty);
            textClean = textClean.Replace("{c_rare}", string.Empty);
            textClean = textClean.Replace("{c_red}", string.Empty);
            textClean = textClean.Replace("{c_resource}", string.Empty);
            textClean = textClean.Replace("{c_RuneCondition}", string.Empty);
            textClean = textClean.Replace("{C_RuneCondition}", string.Empty);
            textClean = textClean.Replace("{c_RuneEffect}", string.Empty);
            textClean = textClean.Replace("{c_unique}", string.Empty);
            textClean = textClean.Replace("{c_white}", string.Empty);
            textClean = textClean.Replace("{/c_white}", string.Empty);
            textClean = textClean.Replace("{c:FFf74444}", string.Empty);
            textClean = textClean.Replace("{d}", string.Empty);
            textClean = textClean.Replace("{else}", string.Empty);
            textClean = textClean.Replace("{i}", string.Empty);
            textClean = textClean.Replace("{/i}", string.Empty);
            textClean = textClean.Replace("{icon:bullet}", string.Empty);
            textClean = textClean.Replace("{icon:bullet,1.2}", string.Empty);
            textClean = textClean.Replace("{icon:bullet, 1.2}", string.Empty);
            textClean = textClean.Replace("{icon:Marker_Season_Green,2.5}", string.Empty);
            textClean = textClean.Replace("{/if}", string.Empty);
            textClean = textClean.Replace("{if:SF.IsMythic}", string.Empty);
            textClean = textClean.Replace("{u}", string.Empty);
            textClean = textClean.Replace("{/u}", string.Empty);

            return textClean;
        }

        public static string RemoveTextNumericValuePlaceholders(string text)
        {
            string textClean = text.Replace("[100|%|]", "100%");
            textClean = textClean.Replace("[2.5*10]", "25");
            textClean = textClean.Replace("[6*5]", "30");
            textClean = textClean.Replace("{s1}", "#");

            return textClean;
        }

        /// <summary>
        /// Cleanup text for fuzzy searches.
        /// </summary>
        /// <param name="description"></param>
        /// <returns></returns>
        /// <exception cref="NotImplementedException"></exception>
        public static string CleanupDescription(string description)
        {
            string descriptionClean = description.Replace("+", string.Empty);
            descriptionClean = descriptionClean.Replace("#", string.Empty);
            descriptionClean = descriptionClean.Replace("%", string.Empty);
            descriptionClean = descriptionClean.Replace("\r\n", " ");
            descriptionClean = descriptionClean.Replace("  ", " ");
            descriptionClean = descriptionClean.Replace(" .", ".");
            descriptionClean = descriptionClean.Trim();
            
            return descriptionClean;
        }

        public static string ReplaceNumericPlaceholders(string description)
        {
            string pattern = @"\[([^%]+?)\]";
            description = Regex.Replace(description, pattern, "#");

            pattern = @"\[(.+?)\]";
            description = Regex.Replace(description, pattern, "#%");

            //pattern = @"{(.*?)}";
            //description = Regex.Replace(description, pattern, string.Empty);

            // Missed by regex
            description = description.Replace("{VALUE2}", "#");
            description = description.Replace("+{vALUE2}", "+#");
            description = description.Replace("{s1}", "#");
            description = description.Replace("{s2}", "#");

            return description;
        }
    }
}
