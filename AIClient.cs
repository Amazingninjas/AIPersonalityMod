using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using StardewModdingAPI;

namespace AI_Dialogue_Mod
{
    public class AIClient
    {
        private readonly HttpClient _httpClient;
        private readonly IMonitor _monitor;
        private readonly string _serverUrl;

        public AIClient(string serverUrl, IMonitor monitor)
        {
            _serverUrl = serverUrl;
            _monitor = monitor;
            _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        }

        public bool IsAvailable()
        {
            try
            {
                var response = _httpClient.GetAsync($"{_serverUrl}/health").Result;
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                _monitor.Log($"AI server health check failed: {ex.Message}", LogLevel.Warn);
                return false;
            }
        }

        public async Task<string> GenerateDialogueAsync(string npcName, string playerInput, string context = "")
        {
            try
            {
                // Configure NPC personality based on known characters
                var (traits, background) = GetNPCInfo(npcName);
                
                var request = new
                {
                    npc_name = npcName,
                    player_input = playerInput,
                    game_context = context
                };

                var json = Newtonsoft.Json.JsonConvert.SerializeObject(request);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                _monitor.Log($"Sending request to AI server for {npcName}", LogLevel.Debug);
                
                var response = await _httpClient.PostAsync($"{_serverUrl}/generate_dialogue", content);
                
                if (response.IsSuccessStatusCode)
                {
                    var responseJson = await response.Content.ReadAsStringAsync();
                    var dialogueResponse = Newtonsoft.Json.JsonConvert.DeserializeObject<DialogueResponse>(responseJson);
                    
                    _monitor.Log($"Received AI response: {dialogueResponse.Response}", LogLevel.Debug);
                    return dialogueResponse.Response;
                }
                else
                {
                    _monitor.Log($"AI server returned error: {response.StatusCode}", LogLevel.Warn);
                    return GetFallbackResponse(npcName);
                }
            }
            catch (Exception ex)
            {
                _monitor.Log($"Error generating AI dialogue: {ex.Message}", LogLevel.Error);
                return GetFallbackResponse(npcName);
            }
        }

        private (List<string> traits, string background) GetNPCInfo(string npcName)
        {
            // Vanilla NPC personalities
            var npcData = new Dictionary<string, (List<string>, string)>
            {
                // Vanilla NPCs
                ["Abigail"] = (new List<string> { "adventurous", "rebellious", "creative" }, "Loves gaming, exploring mines, and playing flute"),
                ["Alex"] = (new List<string> { "athletic", "confident", "friendly" }, "Aspires to be a professional gridball player"),
                ["Elliott"] = (new List<string> { "romantic", "creative", "introverted" }, "Writer living in a beach cabin"),
                ["Harvey"] = (new List<string> { "caring", "anxious", "professional" }, "Town doctor who worries about everyone's health"),
                ["Sam"] = (new List<string> { "energetic", "friendly", "immature" }, "Loves skateboarding and playing in a band"),
                ["Sebastian"] = (new List<string> { "brooding", "creative", "introverted" }, "Programmer and motorcycle enthusiast"),
                ["Shane"] = (new List<string> { "grumpy", "depressed", "caring" }, "Works at Joja Mart, struggles with depression"),
                ["Emily"] = (new List<string> { "spiritual", "creative", "eccentric" }, "Works at the saloon, loves crystals and sewing"),
                ["Haley"] = (new List<string> { "vain", "materialistic", "growing" }, "Photographer who learns to appreciate simpler things"),
                ["Leah"] = (new List<string> { "artistic", "independent", "nature_lover" }, "Sculptor living in the woods"),
                ["Maru"] = (new List<string> { "intelligent", "inventive", "curious" }, "Nurse and scientist who loves astronomy"),
                ["Penny"] = (new List<string> { "shy", "caring", "traditional" }, "Teaches the village children, lives with her alcoholic mother"),
                ["Caroline"] = (new List<string> { "proper", "mysterious", "green_thumb" }, "Runs a tea shop, has a secret garden"),
                ["Clint"] = (new List<string> { "shy", "lonely", "craftsman" }, "Town blacksmith with a crush on Emily"),
                ["Demetrius"] = (new List<string> { "scientific", "logical", "protective" }, "Scientist and stepfather to Maru"),
                ["Evelyn"] = (new List<string> { "grandmotherly", "sweet", "traditional" }, "Loves baking and gardening with her husband George"),
                ["George"] = (new List<string> { "grumpy", "disabled", "softhearted" }, "Wheelchair-bound veteran who warms up to the farmer"),
                ["Gus"] = (new List<string> { "friendly", "generous", "businessman" }, "Owner of the Stardrop Saloon"),
                ["Jas"] = (new List<string> { "young", "playful", "shy", "imaginative", "innocent" }, "Young girl who loves horses and flowers, age 5-7"),
                ["Jodi"] = (new List<string> { "motherly", "stressed", "caring" }, "Mother of Sam and Vincent, military wife"),
                ["Kent"] = (new List<string> { "traumatized", "serious", "family_man" }, "Returns from war with PTSD"),
                ["Lewis"] = (new List<string> { "politician", "secretive", "responsible" }, "Mayor of Pelican Town"),
                ["Linus"] = (new List<string> { "hermit", "spiritual", "kind" }, "Lives in a tent, finds peace in nature"),
                ["Marnie"] = (new List<string> { "caring", "responsible", "lonely" }, "Runs the ranch, cares for animals and Jas"),
                ["Pam"] = (new List<string> { "alcoholic", "rough", "regretful" }, "Bus driver struggling with addiction"),
                ["Pierre"] = (new List<string> { "businessman", "competitive", "family_man" }, "Runs the general store"),
                ["Robin"] = (new List<string> { "craftsman", "friendly", "motherly" }, "Carpenter and mother of Sebastian and Maru"),
                ["Vincent"] = (new List<string> { "young", "playful", "energetic", "curious", "innocent" }, "Young boy who loves bugs and adventure, age 6-8"),
                ["Willy"] = (new List<string> { "salt_of_earth", "independent", "fisherman" }, "Fisherman who loves the sea"),
                ["Wizard"] = (new List<string> { "mysterious", "powerful", "isolated" }, "Lives in the tower, studies magic"),
                ["Leo"] = (new List<string> { "young", "wild", "nature_lover", "innocent", "brave" }, "Island child learning to live in the valley, age 8-10")
            };

            // Add SVE NPCs (these will be configured on the server side)
            var sveNpcs = new Dictionary<string, (List<string>, string)>
            {
                ["Sophia"] = (new List<string> { "creative", "anxious", "passionate" }, "Runs a winery, loves gemstones and fantasy"),
                ["Victor"] = (new List<string> { "intellectual", "romantic", "ambitious" }, "Wants to be a writer, loves books and culture"),
                ["Olivia"] = (new List<string> { "sophisticated", "wealthy", "motherly" }, "Victor's mother, enjoys luxury and wine"),
                ["Andy"] = (new List<string> { "grumpy", "isolated", "softhearted" }, "Old farmer who lost his family"),
                ["Susan"] = (new List<string> { "motherly", "traditional", "caring" }, "Claire's mother, runs a small shop"),
                ["Claire"] = (new List<string> { "ambitious", "stressed", "dreamer" }, "Works at Joja Mart, wants to escape"),
                ["Martin"] = (new List<string> { "scholarly", "absent_minded", "curious" }, "Researcher studying the valley"),
                ["Gunther"] = (new List<string> { "historical", "knowledgeable", "reserved" }, "Museum curator returned to life"),
                ["Morgan"] = (new List<string> { "mysterious", "magical", "isolated" }, "Wizard's apprentice")
            };

            // Ridgeside Village NPCs
            var ridgesideNpcs = new Dictionary<string, (List<string>, string)>
            {
                ["Flor"] = (new List<string> { "energetic", "friendly", "nature_lover" }, "Loves flowers and running"),
                ["Alissa"] = (new List<string> { "shy", "artistic", "romantic" }, "Loves painting and quiet moments"),
                ["Yuki"] = (new List<string> { "serious", "responsible", "protective" }, "Older sister who runs a shop"),
                ["Ian"] = (new List<string> { "friendly", "outgoing", "businessman" }, "Runs the general store"),
                ["Maddie"] = (new List<string> { "rebellious", "fashionable", "confident" }, "Loves fashion and adventure"),
                ["Kiwi"] = (new List<string> { "playful", "mischievous", "energetic" }, "Young and always getting into trouble"),
                ["Trinnie"] = (new List<string> { "shy", "sweet", "nature_lover" }, "Loves animals and quiet forest walks"),
                ["Bert"] = (new List<string> { "grumpy", "lonely", "softhearted" }, "Old man who warms up slowly"),
                ["Lenny"] = (new List<string> { "wise", "spiritual", "mysterious" }, "Elder with knowledge of ancient ways")
            };

            // East Scarp NPCs
            var eastScarpNpcs = new Dictionary<string, (List<string>, string)>
            {
                ["Juliet"] = (new List<string> { "artistic", "romantic", "creative" }, "Painter living in East Scarp, loves art and beauty"),
                ["Jasper"] = (new List<string> { "mysterious", "magical", "isolated" }, "Practicing wizard with a dark past"),
                ["Lavril"] = (new List<string> { "friendly", "energetic", "helpful" }, "Runs a shop in East Scarp, always cheerful"),
                ["Jace"] = (new List<string> { "friendly", "adventurous", "optimistic" }, "Treasure hunter who loves exploring"),
                ["Zic"] = (new List<string> { "eccentric", "inventive", "enthusiastic" }, "Inventor with wild ideas and contraptions"),
                ["Morris"] = (new List<string> { "businessman", "ambitious", "cold" }, "Joja Corporation manager with corporate mindset"),
                ["Lacey"] = (new List<string> { "professional", "organized", "caring" }, "Works at the clinic, very health-conscious"),
                ["Rory"] = (new List<string> { "young", "playful", "imaginative", "innocent" }, "Child who loves playing and exploring, age 6-8")
            };

            if (npcData.ContainsKey(npcName))
                return npcData[npcName];
            if (sveNpcs.ContainsKey(npcName))
                return sveNpcs[npcName];
            if (ridgesideNpcs.ContainsKey(npcName))
                return ridgesideNpcs[npcName];
            if (eastScarpNpcs.ContainsKey(npcName))
                return eastScarpNpcs[npcName];

            // Default for unknown NPCs
            return (new List<string> { "friendly", "neutral" }, "A resident of Stardew Valley");
        }

        private string GetFallbackResponse(string npcName)
        {
            var fallbacks = new[]
            {
                $"{npcName} seems lost in thought...",
                $"{npcName} smiles but doesn't respond.",
                $"{npcName} nods thoughtfully.",
                $"{npcName} looks at you curiously."
            };
            
            var random = new Random();
            return fallbacks[random.Next(fallbacks.Length)];
        }
    }

    public class DialogueResponse
    {
        [Newtonsoft.Json.JsonProperty("response")]
        public string Response { get; set; }
        
        [Newtonsoft.Json.JsonProperty("emotions")]
        public List<string> Emotions { get; set; }
        
        [Newtonsoft.Json.JsonProperty("memory_id")]
        public string MemoryId { get; set; }
    }
}