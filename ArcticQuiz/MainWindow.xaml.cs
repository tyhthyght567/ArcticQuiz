using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace ArcticQuiz
{
    public partial class MainWindow : Window
    {
        private readonly QuizManager _quizManager;
        private readonly DispatcherTimer _thinkTimer; private readonly DispatcherTimer _quizStopwatchTimer;
        private int _elapsedSeconds;



        private Quiz? _currentQuiz;
        private int _currentQuestionIndex;
        private int _correctAnswersCount;
        private int _wrongAnswersCount;
        private int _earnedPoints;
        private int _totalMaxPoints;
        private bool _isAnswerSubmitted;

        public MainWindow()

        {
            InitializeComponent();

            var storage = new JsonDataStorage<List<Quiz>>();
            _quizManager = new QuizManager(storage);
            _quizManager.QuizzesUpdated += RefreshQuizzesList;
            _quizManager.AnswerEvaluated += OnAnswerEvaluated;

            _thinkTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(6)
            };
            _thinkTimer.Tick += ThinkTimer_Tick;
            _quizStopwatchTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            _quizStopwatchTimer.Tick += (s, e) =>
            {
                _elapsedSeconds++;
                TimerTextBlock.Text = $"⏱ {TimeSpan.FromSeconds(_elapsedSeconds):mm\\:ss}";
            };


            RefreshQuizzesList();
            SetHuskyState("husky_hi.png", "Гав! Привет! Выбирай тему слева, и мы начнём!");
        }

        private void RefreshQuizzesList()
        {
            QuizzesListBox.ItemsSource = null;
            QuizzesListBox.ItemsSource = _quizManager.Quizzes;
            if (_quizManager.Quizzes.Count > 0)
            {
                QuizzesListBox.SelectedIndex = 0;
            }
        }

        private void SetHuskyState(string imageFileName, string speech)
        {
            try
            {
                HuskyImage.Source = new BitmapImage(new Uri($"pack://application:,,,/Images/{imageFileName}"));

                var fadeIn = new DoubleAnimation(0.25, 1.0, TimeSpan.FromMilliseconds(320));
                HuskyImage.BeginAnimation(OpacityProperty, fadeIn);
                SpeechBubble.BeginAnimation(OpacityProperty, fadeIn);
            }
            catch
            {
            }
            HuskySpeechText.Text = speech;
        }

        private void ThinkTimer_Tick(object? sender, EventArgs e)
        {
            _thinkTimer.Stop();
            if (!_isAnswerSubmitted)
            {
                SetHuskyState("husky_think.png", "Хм-м... Сложный вопрос? Не спеши, подумай как следует!");
            }
        }

        private void OnAnswerEvaluated(bool isCorrect, string phrase)
        {
            if (isCorrect)
            {
                SetHuskyState("husky_happy.png", phrase);
            }
            else
            {
                SetHuskyState("husky_sad.png", phrase);
            }
        }

        private void StartQuiz_Click(object sender, RoutedEventArgs e)
        {
            if (QuizzesListBox.SelectedItem is not Quiz selectedQuiz)
            {
                MessageBox.Show("Пожалуйста, выберите викторину из списка.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (selectedQuiz.Questions.Count == 0)
            {
                MessageBox.Show("В этой викторине пока нет вопросов. Добавьте их через кнопку «+ Добавить опрос».", "Пустая викторина", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            BeginQuiz(selectedQuiz);
        }

        private void RestartQuiz_Click(object sender, RoutedEventArgs e)
        {
            if (_currentQuiz != null)
            {
                BeginQuiz(_currentQuiz);
            }
        }

        private void BeginQuiz(Quiz quiz)
        {
            _currentQuiz = quiz;
            _currentQuestionIndex = 0;
            _correctAnswersCount = 0;
            _wrongAnswersCount = 0;
            _earnedPoints = 0;
            _totalMaxPoints = 0;

            foreach (var q in _currentQuiz.Questions)
            {
                _totalMaxPoints += q.Points;
            }

            MenuView.Visibility = Visibility.Collapsed;
            ResultView.Visibility = Visibility.Collapsed;
            QuizView.Visibility = Visibility.Visible;

            QuizHeaderTitle.Text = _currentQuiz.Title;
            _elapsedSeconds = 0;
            TimerTextBlock.Text = "⏱ 00:00";
            _quizStopwatchTimer.Start();

            LoadQuestion();
        }

        private void LoadQuestion()
        {
            if (_currentQuiz == null) return;

            _isAnswerSubmitted = false;
            ActionButton.Content = "Ответить";

            var question = _currentQuiz.Questions[_currentQuestionIndex];
            QuestionCounterText.Text = $"Вопрос {_currentQuestionIndex + 1} из {_currentQuiz.Questions.Count}";
            QuizProgressBar.Maximum = _currentQuiz.Questions.Count;
            QuizProgressBar.Value = _currentQuestionIndex + 1;

            HardBadge.Visibility = question is HardQuestion ? Visibility.Visible : Visibility.Collapsed;
            QuestionTextBlock.Text = question.Text;

            AnswersPanel.Children.Clear();
            var optionStyle = (Style)FindResource("AnswerOptionStyle");

            for (int i = 0; i < question.Options.Count; i++)
            {
                var radio = new RadioButton
                {
                    Content = question.Options[i],
                    Tag = i,
                    Style = optionStyle
                };
                AnswersPanel.Children.Add(radio);
            }

            SetHuskyState("husky_wait.png", "Внимательно читай вопрос, я жду твой ответ!");
            _thinkTimer.Stop();
            _thinkTimer.Start();
        }

        private void ActionButton_Click(object sender, RoutedEventArgs e)
        {
            if (_currentQuiz == null) return;

            if (!_isAnswerSubmitted)
            {
                int selectedIndex = -1;
                foreach (var child in AnswersPanel.Children)
                {
                    if (child is RadioButton rb && rb.IsChecked == true)
                    {
                        selectedIndex = (int)rb.Tag;
                        break;
                    }
                }

                if (selectedIndex == -1)
                {
                    MessageBox.Show("Выберите один из вариантов ответа!", "Ответ не выбран", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                _thinkTimer.Stop();
                _isAnswerSubmitted = true;

                var question = _currentQuiz.Questions[_currentQuestionIndex];
                bool isCorrect = question.CheckAnswer(selectedIndex);

                if (isCorrect)
                {
                    _correctAnswersCount++;
                    _earnedPoints += question.Points;
                }
                else
                {
                    _wrongAnswersCount++;
                }

                foreach (var child in AnswersPanel.Children)
                {
                    if (child is RadioButton rb)
                    {
                        rb.IsEnabled = false;
                        int idx = (int)rb.Tag;
                        if (idx == question.CorrectOptionIndex)
                        {
                            rb.Foreground = (Brush)FindResource("SuccessBrush");
                            rb.FontWeight = FontWeights.Bold;
                        }
                        else if (idx == selectedIndex && !isCorrect)
                        {
                            rb.Foreground = (Brush)FindResource("DangerBrush");
                        }
                    }
                }

                _quizManager.NotifyAnswerEvaluated(isCorrect);
                ActionButton.Content = _currentQuestionIndex + 1 < _currentQuiz.Questions.Count
                    ? "Следующий вопрос →"
                    : "Показать результаты 🏆";
            }
            else
            {
                _currentQuestionIndex++;
                if (_currentQuestionIndex < _currentQuiz.Questions.Count)
                {
                    LoadQuestion();
                }
                else
                {
                    ShowResults(); _quizStopwatchTimer.Stop();
                    FinalTimeText.Text = $"⏱ Время прохождения: {TimeSpan.FromSeconds(_elapsedSeconds):mm\\:ss}";

                }
            }
        }

        private void ShowResults()
        {
            _thinkTimer.Stop(); _quizStopwatchTimer.Stop();

            QuizView.Visibility = Visibility.Collapsed;
            ResultView.Visibility = Visibility.Visible;

            ScoreSummaryText.Text = $"Набрано баллов: {_earnedPoints} из {_totalMaxPoints}";
            CorrectCountText.Text = $"✔ Правильных ответов: {_correctAnswersCount}";
            WrongCountText.Text = $"✖ Ошибок: {_wrongAnswersCount}";

            SetHuskyState("husky_win.png", "Ура! Викторина пройдена! Держи заслуженную медаль!");
        }

        private void BackToMenu_Click(object sender, RoutedEventArgs e)
        {
            _thinkTimer.Stop();
            QuizView.Visibility = Visibility.Collapsed;
            ResultView.Visibility = Visibility.Collapsed;
            MenuView.Visibility = Visibility.Visible;

            SetHuskyState("husky_hi.png", "С возвращением! Выбирай следующую тему!");
        }

        private void AddQuestion_Click(object sender, RoutedEventArgs e)
        {
            var addWindow = new AddQuestionWindow(_quizManager)
            {
                Owner = this
            };
            addWindow.ShowDialog();
        }

        private void DeleteQuiz_Click(object sender, RoutedEventArgs e)
        {
            if (QuizzesListBox.SelectedItem is not Quiz selectedQuiz)
            {
                MessageBox.Show("Выберите викторину, которую хотите удалить.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var result = MessageBox.Show($"Удалить викторину «{selectedQuiz.Title}»?", "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                _quizManager.DeleteQuiz(selectedQuiz);
                SetHuskyState("husky_hi.png", "Викторина удалена! Можем выбрать другую или создать новую.");
            }
        }
    }
}