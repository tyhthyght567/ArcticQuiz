using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;


namespace ArcticQuiz
{
    public partial class MainWindow : Window
    {
        private readonly QuizManager _manager;
        private Quiz? _activeQuiz;
        private int _currentQuestionIndex;
        private int _correctAnswersCount;
        private int _earnedPoints;
        private int _maxPossiblePoints;

        public MainWindow()
        {
            InitializeComponent();

            _manager = new QuizManager(new JsonQuizStorage());
            _manager.QuizzesUpdated += RefreshQuizzesList;
            _manager.WrongAnswerMade += ShowHuskySupport;

            RefreshQuizzesList();
        }

        private void ShowHuskySupport(string supportMessage)
        {
            HuskySpeechText.Text = supportMessage;
            HuskySupportPanel.Visibility = Visibility.Visible;

            var slideUp = new DoubleAnimation
            {
                From = 120,
                To = 0,
                Duration = TimeSpan.FromMilliseconds(400),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };

            HuskySlideTransform.BeginAnimation(TranslateTransform.YProperty, slideUp);
        }


        private void RefreshQuizzesList()
        {
            int prevIndex = QuizzesListBox.SelectedIndex;
            QuizzesListBox.ItemsSource = null;
            QuizzesListBox.ItemsSource = _manager.Quizzes;

            if (_manager.Quizzes.Count > 0)
            {
                QuizzesListBox.SelectedIndex = prevIndex >= 0 && prevIndex < _manager.Quizzes.Count ? prevIndex : 0;
            }
        }

        private void StartQuizButton_Click(object sender, RoutedEventArgs e)
        {
            if (QuizzesListBox.SelectedItem is not Quiz selectedQuiz)
            {
                MessageBox.Show("Сначала выберите викторину из списка.");
                return;
            }

            if (selectedQuiz.Questions.Count == 0)
            {
                MessageBox.Show("В этой викторине пока нет вопросов.");
                return;
            }

            _activeQuiz = selectedQuiz;
            _currentQuestionIndex = 0;
            _correctAnswersCount = 0;
            _earnedPoints = 0;
            _maxPossiblePoints = _activeQuiz.Questions.Sum(q => q.Points);

            WelcomePanel.Visibility = Visibility.Collapsed;
            ResultsPanel.Visibility = Visibility.Collapsed;
            QuizPlayPanel.Visibility = Visibility.Visible;

            ShowCurrentQuestion();
        }

        private void ShowCurrentQuestion()
        {
            if (_activeQuiz == null) return;

            var question = _activeQuiz.Questions[_currentQuestionIndex];
            int total = _activeQuiz.Questions.Count;

            ActiveQuizTitleText.Text = _activeQuiz.Title;
            ProgressText.Text = $"Вопрос {_currentQuestionIndex + 1} из {total}";
            LiveScoreText.Text = $"Баллы: {_earnedPoints}";
            QuizProgressBar.Value = ((double)(_currentQuestionIndex + 1) / total) * 100;

            DifficultyText.Text = question.DifficultyLabel;
            if (question is BonusQuestion)
            {
                DifficultyBadge.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#28405B"));
                DifficultyText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFFFFF"));
            }
            else
            {
                DifficultyBadge.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D0DFEB"));
                DifficultyText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#28405B"));
            }

            QuestionTextBlock.Text = question.Text;
            Opt0Radio.Content = question.Options[0];
            Opt1Radio.Content = question.Options[1];
            Opt2Radio.Content = question.Options[2];
            Opt3Radio.Content = question.Options[3];

            Opt0Radio.IsChecked = false;
            Opt1Radio.IsChecked = false;
            Opt2Radio.IsChecked = false;
            Opt3Radio.IsChecked = false;

            SetOptionsEnabled(true);
            FeedbackBorder.Visibility = Visibility.Collapsed;
            HuskySupportPanel.Visibility = Visibility.Collapsed;
            SubmitAnswerButton.Visibility = Visibility.Visible;
            NextQuestionButton.Visibility = Visibility.Collapsed;
        }

        private void SubmitAnswerButton_Click(object sender, RoutedEventArgs e)
        {
            if (_activeQuiz == null) return;

            int selectedIndex = -1;
            if (Opt0Radio.IsChecked == true) selectedIndex = 0;
            else if (Opt1Radio.IsChecked == true) selectedIndex = 1;
            else if (Opt2Radio.IsChecked == true) selectedIndex = 2;
            else if (Opt3Radio.IsChecked == true) selectedIndex = 3;

            if (selectedIndex == -1)
            {
                MessageBox.Show("Выберите один из вариантов ответа.");
                return;
            }

            var question = _activeQuiz.Questions[_currentQuestionIndex];
            bool isCorrect = question.CheckAnswer(selectedIndex);

            SetOptionsEnabled(false);
            FeedbackBorder.Visibility = Visibility.Visible;

            if (isCorrect)
            {
                _correctAnswersCount++;
                _earnedPoints += question.Points;
                LiveScoreText.Text = $"Баллы: {_earnedPoints}";

                FeedbackBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DCFCE7"));
                FeedbackText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#166534"));
                FeedbackText.Text = $"✔ Верно! +{question.Points} балл(а)";
            }
            else
            {
                string rightAnswer = question.Options[question.CorrectOptionIndex];
                FeedbackBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FDE8EA"));
                FeedbackText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#991B1B"));
                FeedbackText.Text = $"✖ Неверно. Правильный ответ: {rightAnswer}";

                _manager.NotifyWrongAnswer();
            }

            SubmitAnswerButton.Visibility = Visibility.Collapsed;
            NextQuestionButton.Content = _currentQuestionIndex + 1 < _activeQuiz.Questions.Count
                ? "Следующий вопрос →"
                : "Завершить викторину";
            NextQuestionButton.Visibility = Visibility.Visible;
        }

        private void NextQuestionButton_Click(object sender, RoutedEventArgs e)
        {
            if (_activeQuiz == null) return;

            _currentQuestionIndex++;
            if (_currentQuestionIndex < _activeQuiz.Questions.Count)
            {
                ShowCurrentQuestion();
            }
            else
            {
                QuizPlayPanel.Visibility = Visibility.Collapsed;
                ResultsPanel.Visibility = Visibility.Visible;

                ResultAnswersText.Text = $"Правильных ответов: {_correctAnswersCount} из {_activeQuiz.Questions.Count}";
                ResultPointsText.Text = $"Набрано баллов: {_earnedPoints} из {_maxPossiblePoints}";
            }
        }

        private void RestartQuizButton_Click(object sender, RoutedEventArgs e)
        {
            StartQuizButton_Click(sender, e);
        }

        private void OpenAddQuestionButton_Click(object sender, RoutedEventArgs e)
        {
            string? selectedTitle = (QuizzesListBox.SelectedItem as Quiz)?.Title;
            var window = new AddQuestionWindow(_manager, selectedTitle) { Owner = this };
            window.ShowDialog();
        }

        private void DeleteQuizButton_Click(object sender, RoutedEventArgs e)
        {
            if (QuizzesListBox.SelectedItem is not Quiz selectedQuiz) return;

            var confirm = MessageBox.Show($"Удалить викторину «{selectedQuiz.Title}»?", "Подтверждение", MessageBoxButton.YesNo);
            if (confirm == MessageBoxResult.Yes)
            {
                _manager.DeleteQuiz(selectedQuiz);
                WelcomePanel.Visibility = Visibility.Visible;
                QuizPlayPanel.Visibility = Visibility.Collapsed;
                ResultsPanel.Visibility = Visibility.Collapsed;
            }
        }

        private void SetOptionsEnabled(bool isEnabled)
        {
            Opt0Radio.IsEnabled = isEnabled;
            Opt1Radio.IsEnabled = isEnabled;
            Opt2Radio.IsEnabled = isEnabled;
            Opt3Radio.IsEnabled = isEnabled;
        }
    }
}