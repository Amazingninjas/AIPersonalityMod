using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;
using System.Net.Http;
using System.Text;

namespace AI_Dialogue_Mod
{
    public class ModEntry : Mod
    {
        private ModConfig Config;
        private AIClient AiClient;
        private bool IsCoolingDown = false;
        private DateTime LastActivationTime;
        private Dictionary<string, DateTime> NpcCooldowns = new Dictionary<string, DateTime>();

        public override void Entry(IModHelper helper)
        {
            // Load config
            this.Config = this.Helper.ReadConfig<ModConfig>();
            
            // Initialize AI client
            this.AiClient = new AIClient(this.Config.ServerUrl, this.Monitor);

            // Set up event handlers
            helper.Events.Input.ButtonPressed += this.OnButtonPressed;
            helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
            helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;

            this.Monitor.Log("AI Dialogue Mod loaded successfully!", LogLevel.Info);
            this.Monitor.Log($"Activation key: {this.Config.ActivationKey}", LogLevel.Debug);
        }
	
        private string GenerateUserID()
        {
            try
            {
                // Method 1: Use farm name + player name + unique ID from save
                string farmName = Game1.player.farmName.Value;
                string playerName = Game1.player.Name;
                string uniqueId = Game1.player.UniqueMultiplayerID.ToString();
                
                // Sanitize names
                string sanitizedFarmName = System.Text.RegularExpressions.Regex.Replace(farmName, @"[^a-zA-Z0-9_-]", "");
                string sanitizedPlayerName = System.Text.RegularExpressions.Regex.Replace(playerName, @"[^a-zA-Z0-9_-]", "");
                
                // Create a consistent user ID
                string userId = $"{sanitizedFarmName}_{sanitizedPlayerName}_{uniqueId}";
                
                this.Monitor.Log($"Generated User ID: {userId}", LogLevel.Debug);
                return userId;
            }
            catch (Exception ex)
            {
                // Fallback: Use a hash of machine name + random ID
                string fallbackId = $"fallback_{System.Environment.MachineName}_{Guid.NewGuid().ToString("N").Substring(0, 8)}";
                this.Monitor.Log($"Using fallback User ID: {fallbackId} - Error: {ex.Message}", LogLevel.Warn);
                return fallbackId;
            }
        }	

        private void OnGameLaunched(object sender, GameLaunchedEventArgs e)
        {
            // Check if AI server is available
            if (this.AiClient.IsAvailable())
            {
                this.Monitor.Log("✅ AI server is connected and ready!", LogLevel.Info);
            }
            else
            {
                this.Monitor.Log("❌ AI server is not available. Using fallback responses.", LogLevel.Warn);
            }
        }

        private void OnButtonPressed(object sender, ButtonPressedEventArgs e)
        {
            // Only handle the configured activation key
            if (e.Button.ToString() != this.Config.ActivationKey)
                return;

            // Only work when player is free and in a location with NPCs
            if (!Context.IsPlayerFree || Game1.activeClickableMenu != null)
                return;

            try
            {
                // Check global cooldown
                if (this.IsCoolingDown)
                {
                    var timeLeft = this.Config.CooldownSeconds - (DateTime.Now - this.LastActivationTime).TotalSeconds;
                    if (timeLeft > 0)
                    {
                        Game1.addHUDMessage(new HUDMessage($"Wait {timeLeft:F1}s before using AI dialogue again", 3));
                        return;
                    }
                    this.IsCoolingDown = false;
                }

                // Get NPC player is facing
                var npc = this.GetFacingNPC();
                if (npc == null)
                {
                    Game1.addHUDMessage(new HUDMessage("No NPC in front of you", 2));
                    return;
                }

                // Check NPC-specific cooldown
                if (this.NpcCooldowns.ContainsKey(npc.Name))
                {
                    var npcCooldown = this.NpcCooldowns[npc.Name];
                    var timeLeft = this.Config.CooldownSeconds - (DateTime.Now - npcCooldown).TotalSeconds;
                    if (timeLeft > 0)
                    {
                        Game1.addHUDMessage(new HUDMessage($"{npc.Name} needs {timeLeft:F1}s before talking again", 3));
                        return;
                    }
                }

                // Generate AI dialogue
                this.GenerateAIDialogue(npc);
            }
            catch (Exception ex)
            {
                this.Monitor.Log($"Error in button press handler: {ex.Message}", LogLevel.Error);
            }
        }

        private void GenerateAIDialogue(NPC npc)
        {
            try
            {
                // Set cooldowns
                this.LastActivationTime = DateTime.Now;
                this.IsCoolingDown = true;
                this.NpcCooldowns[npc.Name] = DateTime.Now;

                // Get game context for the prompt
                var context = this.GetGameContext(npc);

                // Show waiting message
                Game1.addHUDMessage(new HUDMessage($"Asking {npc.Name}...", 1));

                // Generate dialogue asynchronously
                Task.Run(async () =>
                {
                    try
                    {
                        // Generate user ID for this save file
                        string userId = this.GenerateUserID();
                        
                        var request = new
                        {
                            npc_name = npc.Name,
                            player_input = "What's on your mind?",
                            game_context = context,
                            user_id = userId  // Add user ID to request
                        };

                        var json = Newtonsoft.Json.JsonConvert.SerializeObject(request);
                        var content = new StringContent(json, Encoding.UTF8, "application/json");

                        this.Monitor.Log($"Sending request for user {userId}", LogLevel.Debug);
                        
                        // Use HttpClient to send the request
                        using (var httpClient = new HttpClient())
                        {
                            httpClient.Timeout = TimeSpan.FromSeconds(30);
                            var response = await httpClient.PostAsync($"{this.Config.ServerUrl}/generate_dialogue", content);
                            
                            if (response.IsSuccessStatusCode)
                            {
                                var responseJson = await response.Content.ReadAsStringAsync();
                                var dialogueResponse = Newtonsoft.Json.JsonConvert.DeserializeObject<DialogueResponse>(responseJson);
                                
                                // Switch back to game thread to show dialogue
                                this.Helper.Events.GameLoop.UpdateTicked += ShowDialogueWhenReady;

                                void ShowDialogueWhenReady(object sender, UpdateTickedEventArgs e)
                                {
                                    this.Helper.Events.GameLoop.UpdateTicked -= ShowDialogueWhenReady;
                                    
                                    if (Game1.activeClickableMenu == null)
                                    {
                                        // Display the dialogue
                                        Game1.drawObjectDialogue(dialogueResponse.Response);
                                        this.Monitor.Log($"Set AI dialogue for {npc.Name}: {dialogueResponse.Response}", LogLevel.Debug);
                                    }
                                }
                            }
                            else
                            {
                                this.Monitor.Log($"API Error: {response.StatusCode}", LogLevel.Warn);
                                this.Helper.Events.GameLoop.UpdateTicked += ShowErrorWhenReady;

                                void ShowErrorWhenReady(object sender, UpdateTickedEventArgs e)
                                {
                                    this.Helper.Events.GameLoop.UpdateTicked -= ShowErrorWhenReady;
                                    Game1.addHUDMessage(new HUDMessage($"Couldn't connect to {npc.Name}", 2));
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        this.Monitor.Log($"Error generating AI dialogue: {ex.Message}", LogLevel.Error);
                        
                        this.Helper.Events.GameLoop.UpdateTicked += ShowErrorWhenReady;

                        void ShowErrorWhenReady(object sender, UpdateTickedEventArgs e)
                        {
                            this.Helper.Events.GameLoop.UpdateTicked -= ShowErrorWhenReady;
                            Game1.addHUDMessage(new HUDMessage($"Couldn't connect to {npc.Name}", 2));
                        }
                    }
                });
            }
            catch (Exception ex)
            {
                this.Monitor.Log($"Error in dialogue generation: {ex.Message}", LogLevel.Error);
            }
        }

        private NPC GetFacingNPC()
        {
            var player = Game1.player;
            var location = player.currentLocation;
            
            // Use Tile property instead of getTileLocation() for Stardew Valley 1.6+
            var playerTile = player.Tile;
            var facingDirection = player.FacingDirection;

            // Get tile in front of player based on facing direction
            var targetTile = facingDirection switch
            {
                0 => new Vector2(playerTile.X, playerTile.Y - 1), // Up
                1 => new Vector2(playerTile.X + 1, playerTile.Y), // Right
                2 => new Vector2(playerTile.X, playerTile.Y + 1), // Down
                3 => new Vector2(playerTile.X - 1, playerTile.Y), // Left
                _ => playerTile
            };

            // Check for NPCs at the target tile
            foreach (var character in location.characters)
            {
                if (character is NPC npc && npc.Tile == targetTile)
                {
                    return npc;
                }
            }

            // If no NPC at exact tile, check nearby tiles (within 1 tile radius)
            foreach (var character in location.characters)
            {
                if (character is NPC npc)
                {
                    var npcTile = npc.Tile;
                    var distance = Math.Abs(npcTile.X - targetTile.X) + Math.Abs(npcTile.Y - targetTile.Y);
                    if (distance <= 1.5f) // Within 1.5 tiles
                    {
                        return npc;
                    }
                }
            }

            return null;
        }

        private string GetGameContext(NPC npc)
        {
            var context = new List<string>
            {
                $"Season: {Game1.currentSeason}",
                $"Weather: {(Game1.isRaining ? "rainy" : Game1.isSnowing ? "snowy" : "sunny")}",
                $"Time: {Game1.timeOfDay}",
                $"Location: {Game1.player.currentLocation.Name}",
                $"HeartLevel: {GetHeartLevel(npc)}",
                $"RelationshipStatus: {GetRelationshipStatus(npc)}",
                $"AgeCategory: {GetAgeCategory(npc)}"
            };

            return string.Join(". ", context);
        }

        private int GetHeartLevel(NPC npc)
        {
            try
            {
                if (Game1.player.friendshipData.ContainsKey(npc.Name))
                {
                    int points = Game1.player.friendshipData[npc.Name].Points;
                    int hearts = points / 200;  // 200 points = 1 heart
                    this.Monitor.Log($"Heart level for {npc.Name}: {hearts} hearts ({points} points)", LogLevel.Debug);
                    return hearts;
                }
                else
                {
                    this.Monitor.Log($"No friendship data for {npc.Name}, defaulting to 0 hearts", LogLevel.Debug);
                    return 0;
                }
            }
            catch (Exception ex)
            {
                this.Monitor.Log($"Error getting heart level for {npc.Name}: {ex.Message}", LogLevel.Warn);
                return 0;  // Fallback to 0 hearts
            }
        }

        private string GetRelationshipStatus(NPC npc)
        {
            try
            {
                // Check if this NPC is the player's spouse
                if (Game1.player.spouse != null && Game1.player.spouse == npc.Name)
                {
                    this.Monitor.Log($"{npc.Name} is married to the player", LogLevel.Debug);
                    return "married";
                }

                // Check friendship data for dating status
                if (Game1.player.friendshipData.ContainsKey(npc.Name))
                {
                    var friendship = Game1.player.friendshipData[npc.Name];

                    // Check if dating (has bouquet but not married)
                    if (friendship.IsDating())
                    {
                        this.Monitor.Log($"{npc.Name} is dating the player", LogLevel.Debug);
                        return "dating";
                    }
                }

                // Default: just friends (or strangers)
                return "friend";
            }
            catch (Exception ex)
            {
                this.Monitor.Log($"Error getting relationship status for {npc.Name}: {ex.Message}", LogLevel.Warn);
                return "friend";
            }
        }

        private string GetAgeCategory(NPC npc)
        {
            // List of child NPCs in vanilla Stardew Valley
            var childNPCs = new HashSet<string>
            {
                "Jas",      // Shane's goddaughter
                "Vincent",  // Sam's younger brother
                "Leo"       // Island child (added in 1.5)
            };

            // Check if it's a vanilla child NPC
            if (childNPCs.Contains(npc.Name))
            {
                this.Monitor.Log($"{npc.Name} is a child NPC", LogLevel.Debug);
                return "child";
            }

            // Check if it's a player's child (children born from marriage)
            try
            {
                // Check if the NPC's age field indicates child
                if (npc.Age == 2) // 2 = child in Stardew Valley's age enum
                {
                    this.Monitor.Log($"{npc.Name} has child age", LogLevel.Debug);
                    return "child";
                }

                // Additional check: Player's children
                foreach (var child in Game1.player.getChildren())
                {
                    if (child.Name == npc.Name)
                    {
                        this.Monitor.Log($"{npc.Name} is player's child", LogLevel.Debug);
                        return "child";
                    }
                }
            }
            catch (Exception ex)
            {
                this.Monitor.Log($"Error checking age for {npc.Name}: {ex.Message}", LogLevel.Debug);
            }

            // Default: adult
            return "adult";
        }

        private void OnUpdateTicked(object sender, UpdateTickedEventArgs e)
        {
            // Clear global cooldown when time is up
            if (this.IsCoolingDown && (DateTime.Now - this.LastActivationTime).TotalSeconds >= this.Config.CooldownSeconds)
            {
                this.IsCoolingDown = false;
            }

            // Clean up old NPC cooldowns
            var expiredNpcs = this.NpcCooldowns.Where(pair => 
                (DateTime.Now - pair.Value).TotalSeconds >= this.Config.CooldownSeconds * 2).ToList();
            
            foreach (var expired in expiredNpcs)
            {
                this.NpcCooldowns.Remove(expired.Key);
            }
        }
    }
}