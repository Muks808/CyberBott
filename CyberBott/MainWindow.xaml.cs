using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using MySql.Data.MySqlClient;

namespace CyberBott
{
    public partial class MainWindow : Window
    {
        private CyberBott.ChatEngine engine = new CyberBott.ChatEngine();
        private string connectionString = "server=localhost;user=root;password=YOUR_MYSQL_PASSWORD;database=cyberbot_db;";

        // Quiz Variables (Task 2)
        private int currentQuestionIndex = 0;
        private int quizScore = 0;
        private List<QuizQuestion> quizQuestions;

        public MainWindow()
        {
            InitializeComponent();

            // Ensure database table exists
            InitializeDatabase();

            AppendBotMessage("Hello! Welcome to the Cybersecurity Awareness Bot.");
            AppendBotMessage("Type 'Add task - Update my password' or 'Start quiz' or 'Show activity log'.");

            // Load questions for the game
            quizQuestions = new List<QuizQuestion>
            {
                new QuizQuestion("What should you do if you receive an email asking for your password?",
                    new string[] { "Reply with your password", "Delete the email", "Report the email as phishing", "Ignore it" }, 2),
                new QuizQuestion("A strong password should be at least how many characters?",
                    new string[] { "8", "10", "12", "6" }, 2),
                new QuizQuestion("True or False: Public Wi-Fi is completely safe for banking.",
                    new string[] { "True", "False" }, 1),
                new QuizQuestion("What is social engineering?",
                    new string[] { "Building a social network", "Tricking people into giving info", "Hacking servers", "Writing code" }, 1),
                new QuizQuestion("What does 2FA stand for?",
                    new string[] { "Two-Factor Authentication", "Two-Form Attack", "Token For Access", "Tech File Auth" }, 0),
                new QuizQuestion("True or False: Using the same password for every account is safe.",
                    new string[] { "True", "False" }, 1)
            };
        }

        private void InitializeDatabase()
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = @"CREATE TABLE IF NOT EXISTS tasks (
                        id INT AUTO_INCREMENT PRIMARY KEY,
                        title VARCHAR(100),
                        description TEXT,
                        created_at DATETIME
                    )";
                    using (MySqlCommand cmd = new MySqlCommand(sql, conn)) { cmd.ExecuteNonQuery(); }
                }
            }
            catch { /* Database init error handled silently */ }
        }

        private void SetNameBtn_Click(object sender, RoutedEventArgs e)
        {
            string name = NameBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(name)) name = "Friend";
            engine.SetUserName(name);
            GreetingLabel.Text = $"Hi, {name}!";
            AppendBotMessage($"Nice to meet you, {name}!");
        }

        private void SendBtn_Click(object sender, RoutedEventArgs e) => HandleInput();
        private void InputBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter) HandleInput();
        }

        private void HandleInput()
        {
            string input = InputBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(input)) return;

            AppendUserMessage(input);
            InputBox.Clear();

            string response = engine.GetResponse(input);
            AppendBotMessage(response);
            ChatScroll.ScrollToBottom();
        }

        // --- UI Chat Helper Methods ---
        private void AppendBotMessage(string text)
        {
            var para = new Paragraph();
            para.Inlines.Add(new Run("Bot: ") { Foreground = Brushes.LightGreen, FontWeight = FontWeights.Bold });
            para.Inlines.Add(new Run(text) { Foreground = Brushes.White });
            ChatBox.Document.Blocks.Add(para);
        }

        private void AppendUserMessage(string text)
        {
            string name = engine.UserName ?? "You";
            var para = new Paragraph();
            para.Inlines.Add(new Run($"{name}: ") { Foreground = Brushes.Gold, FontWeight = FontWeights.Bold });
            para.Inlines.Add(new Run(text) { Foreground = Brushes.LightYellow });
            ChatBox.Document.Blocks.Add(para);
        }

        // --- TASK 2: Mini-Game Logic ---
        private void StartQuizBtn_Click(object sender, RoutedEventArgs e)
        {
            currentQuestionIndex = 0;
            quizScore = 0;
            QuizOptions.Children.Clear();
            QuizScoreLabel.Text = "Score: 0 / 0";
            DisplayQuestion();
        }

        private void DisplayQuestion()
        {
            if (currentQuestionIndex >= quizQuestions.Count)
            {
                string finalMsg = $"Quiz complete! Final Score: {quizScore}/{quizQuestions.Count}. ";
                if (quizScore == quizQuestions.Count) finalMsg += "Great job! You're a cybersecurity pro!";
                else finalMsg += "Keep learning to stay safe online!";
                QuizQuestion.Text = finalMsg;
                QuizOptions.Children.Clear();
                return;
            }

            var q = quizQuestions[currentQuestionIndex];
            QuizQuestion.Text = $"Q{currentQuestionIndex + 1}: {q.Question}";
            QuizOptions.Children.Clear();

            for (int i = 0; i < q.Options.Length; i++)
            {
                int index = i; // Capture for closure
                Button btn = new Button
                {
                    Content = $"{(char)(65 + i)}. {q.Options[i]}",
                    Background = new SolidColorBrush(Color.FromRgb(60, 60, 90)),
                    Foreground = Brushes.White,
                    FontFamily = new FontFamily("Consolas"),
                    Margin = new Thickness(0, 5, 0, 5),
                    Padding = new Thickness(10, 5, 10, 5),
                    HorizontalAlignment = HorizontalAlignment.Stretch
                };
                btn.Click += (s, e) => AnswerQuestion(index, q.CorrectIndex);
                QuizOptions.Children.Add(btn);
            }
        }

        private void AnswerQuestion(int selected, int correct)
        {
            foreach (Button btn in QuizOptions.Children) btn.IsEnabled = false;

            if (selected == correct)
            {
                quizScore++;
                AppendBotMessage("Correct! Reinforcing cybersecurity knowledge helps prevent scams.");
            }
            else
            {
                AppendBotMessage($"Incorrect. The correct answer was {(char)(65 + correct)}.");
            }

            QuizScoreLabel.Text = $"Score: {quizScore} / {currentQuestionIndex + 1}";
            currentQuestionIndex++;
            System.Windows.Threading.DispatcherTimer timer = new System.Windows.Threading.DispatcherTimer();
            timer.Interval = TimeSpan.FromSeconds(2);
            timer.Tick += (s, e) => { timer.Stop(); DisplayQuestion(); };
            timer.Start();
        }

        // --- TASK 1: View Tasks from DB ---
        private void RefreshTasks_Click(object sender, RoutedEventArgs e)
        {
            TaskListView.Items.Clear();
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connectionString))
                {
                    conn.Open();
                    string sql = "SELECT title, description, created_at FROM tasks ORDER BY created_at DESC";
                    using (MySqlCommand cmd = new MySqlCommand(sql, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string item = $"[{reader.GetDateTime("created_at"):yyyy-MM-dd}] {reader.GetString("title")}\n   {reader.GetString("description")}";
                            TaskListView.Items.Add(item);
                        }
                    }
                }
            }
            catch { TaskListView.Items.Add("Error loading tasks. Check MySQL connection."); }
        }
    }

    // Helper Class for Quiz Questions
    public class QuizQuestion
    {
        public string Question { get; set; }
        public string[] Options { get; set; }
        public int CorrectIndex { get; set; }

        public QuizQuestion(string q, string[] opts, int correct)
        {
            Question = q;
            Options = opts;
            CorrectIndex = correct;
        }
    }
}