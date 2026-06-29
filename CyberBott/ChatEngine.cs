using System;
using System.Collections.Generic;
using System.Linq;
using MySql.Data.MySqlClient;

namespace CyberBott
{
    public class ChatEngine
    {
        public string UserName { get; private set; } = "Friend";

        // Part 3: Activity Log (Stores last 10 actions)
        private List<string> activityLog = new List<string>();

        // Part 3: Database Connection
        private string connectionString = "server=localhost;user=root;password=YOUR_MYSQL_PASSWORD;database=cyberbot_db;";

        private readonly Random rng = new Random();
        private string lastTopic = "";

        // Existing dictionaries from Part 1 & 2
        private readonly Dictionary<string, List<string>> randomResponses = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase)
        {
            { "phishing", new List<string> { "Be cautious of emails asking for personal information.", "Check the sender's email address carefully." } },
            { "password", new List<string> { "Use a mix of letters, numbers, and symbols.", "Consider using a password manager." } },
            { "scam", new List<string> { "If it sounds too good to be true, it probably is.", "Scammers create urgency to make you act quickly." } },
            { "privacy", new List<string> { "Review your social media privacy settings.", "Use a VPN on public Wi-Fi." } },
            { "malware", new List<string> { "Keep your antivirus updated.", "Avoid downloading from unofficial sources." } }
        };

        // Existing simple responses
        private readonly Dictionary<string, string> simpleResponses = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "hello", "Hi there! Ask me anything about staying safe online." },
            { "bye", "Stay safe out there! Goodbye." },
            { "2fa", "Two-factor authentication adds a second verification step. It's one of the best ways to protect your accounts." }
        };

        public void SetUserName(string name)
        {
            UserName = string.IsNullOrWhiteSpace(name) ? "Friend" : name.Trim();
        }

        public string GetResponse(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return "I didn't catch that.";

            string lower = input.ToLower();

            // TASK 4: Handle Activity Log Request
            if (lower.Contains("show activity log") || lower.Contains("what have you done for me"))
            {
                return GetActivityLog();
            }

            // TASK 3: NLP simulation / Task Assistant (String manipulation)
            // Detect "Add task" variations
            if (lower.Contains("add task") || lower.Contains("add a task") || lower.Contains("remind me to") || lower.Contains("create task"))
            {
                return HandleAddTask(input);
            }

            // TASK 3: Detect "Reminder" variations
            if (lower.Contains("remind me") && lower.Contains("day"))
            {
                return "I can set a reminder for that. Please ensure you added the task first. For example: 'Add task - Update password' then 'Remind me in 3 days'.";
            }

            // TASK 2: Mini-Game Trigger (Will be handled in XAML, but keyword triggers it)
            if (lower.Contains("start quiz") || lower.Contains("play quiz"))
            {
                return "Starting the Cybersecurity Quiz! Please look at the Game tab on the right (or top).";
            }

            // Part 1 & 2 Fallback: Keyword recognition
            foreach (var key in randomResponses.Keys)
            {
                if (lower.Contains(key))
                {
                    lastTopic = key;
                    return GetRandomResponse(key);
                }
            }

            foreach (var key in simpleResponses.Keys)
            {
                if (lower.Contains(key)) return simpleResponses[key];
            }

            return "I'm not sure I understand. Try: 'Add task - Enable 2FA', 'Start quiz', or 'Show activity log'.";
        }

        // --- TASK 1 & 4: Database & Logging logic ---
        private string HandleAddTask(string input)
        {
            // Extract task description (String manipulation - NLP simulation)
            string taskText = input.Replace("add task", "").Replace("add a task", "").Replace("remind me to", "").Trim();
            if (string.IsNullOrWhiteSpace(taskText)) return "Please describe the task. Example: 'Add task - Enable two-factor authentication'.";

            try
            {
                // Part 3: Database Integration (MySQL)
                using (MySqlConnection conn = new MySqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = "INSERT INTO tasks (title, description, created_at) VALUES (@title, @desc, NOW())";
                    using (MySqlCommand cmd = new MySqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@title", taskText.Length > 50 ? taskText.Substring(0, 50) : taskText);
                        cmd.Parameters.AddWithValue("@desc", taskText);
                        cmd.ExecuteNonQuery();
                    }
                }

                // Part 3: Log Activity
                LogAction($"Task added: '{taskText}'");

                return $"Task added: '{taskText}'. Would you like to set a reminder? (e.g. 'Remind me in 3 days')";
            }
            catch (Exception ex)
            {
                return $"Database error: {ex.Message}";
            }
        }

        private string GetActivityLog()
        {
            if (activityLog.Count == 0) return "No actions have been recorded yet.";
            string log = "Here's a summary of recent actions:\n";
            for (int i = Math.Max(0, activityLog.Count - 10); i < activityLog.Count; i++)
            {
                log += $"{i + 1}. {activityLog[i]}\n";
            }
            return log;
        }

        private void LogAction(string action)
        {
            activityLog.Add($"{DateTime.Now:HH:mm} - {action}");
        }

        private string GetRandomResponse(string topic)
        {
            return randomResponses[topic][rng.Next(randomResponses[topic].Count)];
        }
    }
}