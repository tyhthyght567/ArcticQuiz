using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace ArcticQuiz
{
    public partial class AddQuestionWindow : Window
    {
        private readonly QuizManager _manager;

        public AddQuestionWindow(QuizManager manager, string? preselectedQuizTitle = null)
        {
            InitializeComponent();
            _manager = manager;

            QuizTitleComboBox.ItemsSource = _manager.Quizzes.Select(q => q.Title).ToList();
            if (!string.IsNullOrWhiteSpace(preselectedQuizTitle))
            {
                QuizTitleComboBox.Text = preselectedQuizTitle;
            }
            else if (_manager.Quizzes.Count > 0)
            {
                QuizTitleComboBox.SelectedIndex = 0;
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            string quizTitle = QuizTitleComboBox.Text.Trim();
            string questionText = QuestionTextBox.Text.Trim();
            var options = new List<string>
            {
                Option0TextBox.Text.Trim(),
                Option1TextBox.Text.Trim(),
                Option2TextBox.Text.Trim(),
                Option3TextBox.Text.Trim()
            };

            if (string.IsNullOrEmpty(quizTitle) || string.IsNullOrEmpty(questionText) || options.Any(string.IsNullOrEmpty))
            {
                MessageBox.Show("Заполните название викторины, текст вопроса и все 4 варианта ответа.");
                return;
            }

            int correctIndex = 0;
            if (Radio1.IsChecked == true) correctIndex = 1;
            else if (Radio2.IsChecked == true) correctIndex = 2;
            else if (Radio3.IsChecked == true) correctIndex = 3;

            QuestionBase question = IsBonusCheckBox.IsChecked == true
                ? new BonusQuestion()
                : new StandardQuestion();

            question.Text = questionText;
            question.Options = options;
            question.CorrectOptionIndex = correctIndex;

            _manager.AddQuestionToQuiz(quizTitle, question);
            MessageBox.Show("Вопрос успешно добавлен!");

            QuestionTextBox.Clear();
            Option0TextBox.Clear();
            Option1TextBox.Clear();
            Option2TextBox.Clear();
            Option3TextBox.Clear();
            Radio0.IsChecked = true;
            IsBonusCheckBox.IsChecked = false;
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
