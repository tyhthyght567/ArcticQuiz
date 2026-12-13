using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace ArcticQuiz
{
    public partial class AddQuestionWindow : Window
    {
        private readonly QuizManager _quizManager;

        public AddQuestionWindow(QuizManager quizManager)
        {
            InitializeComponent();
            _quizManager = quizManager;

            CategoryComboBox.ItemsSource = _quizManager.Quizzes.Select(q => q.Title).ToList();
            if (CategoryComboBox.Items.Count > 0)
            {
                CategoryComboBox.SelectedIndex = 0;
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            string category = CategoryComboBox.Text.Trim();
            string questionText = QuestionTextBox.Text.Trim();

            var options = new List<string>
            {
                Option0TextBox.Text.Trim(),
                Option1TextBox.Text.Trim(),
                Option2TextBox.Text.Trim(),
                Option3TextBox.Text.Trim()
            };

            if (string.IsNullOrWhiteSpace(category) || string.IsNullOrWhiteSpace(questionText))
            {
                MessageBox.Show("Укажите тему викторины и текст вопроса.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (options.Any(string.IsNullOrWhiteSpace))
            {
                MessageBox.Show("Заполните все 4 варианта ответа.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int correctIndex = 0;
            if (Radio1.IsChecked == true) correctIndex = 1;
            else if (Radio2.IsChecked == true) correctIndex = 2;
            else if (Radio3.IsChecked == true) correctIndex = 3;

            QuestionBase newQuestion = HardCheckBox.IsChecked == true
                ? new HardQuestion()
                : new StandardQuestion();

            newQuestion.Text = questionText;
            newQuestion.Options = options;
            newQuestion.CorrectOptionIndex = correctIndex;

            _quizManager.AddQuestionToQuiz(category, newQuestion);
            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
