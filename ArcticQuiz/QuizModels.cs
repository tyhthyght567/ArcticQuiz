using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Documents;

namespace ArcticQuiz
{
    public interface IDataStorage<T>
    {
        void Save(string filePath, T data);
        T Load(string filePath);
    }

    public class JsonDataStorage<T> : IDataStorage<T> where T : new()
    {
        private readonly JsonSerializerOptions _options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        public void Save(string filePath, T data)
        {
            string json = JsonSerializer.Serialize(data, _options);
            File.WriteAllText(filePath, json);
        }

        public T Load(string filePath)
        {
            if (!File.Exists(filePath))
                return new T();

            try
            {
                string json = File.ReadAllText(filePath);
                return JsonSerializer.Deserialize<T>(json, _options) ?? new T();
            }
            catch
            {
                return new T();
            }
        }
    }

    [JsonDerivedType(typeof(StandardQuestion), typeDiscriminator: "standard")]
    [JsonDerivedType(typeof(HardQuestion), typeDiscriminator: "hard")]
    public abstract class QuestionBase
    {
        private string _text = string.Empty;
        private List<string> _options = new List<string>();
        private int _correctOptionIndex;

        public string Text
        {
            get => _text;
            set => _text = string.IsNullOrWhiteSpace(value) ? "Вопрос без текста" : value;
        }

        public List<string> Options
        {
            get => _options;
            set => _options = value ?? new List<string>();
        }

        public int CorrectOptionIndex
        {
            get => _correctOptionIndex;
            set => _correctOptionIndex = value;
        }

        public abstract int Points { get; }

        public virtual bool CheckAnswer(int selectedIndex)
        {
            return selectedIndex == CorrectOptionIndex;
        }
    }

    public class StandardQuestion : QuestionBase
    {
        public override int Points => 1;
    }

    public class HardQuestion : QuestionBase
    {
        public override int Points => 2;
    }

    public class Quiz
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public List<QuestionBase> Questions { get; set; } = new List<QuestionBase>();
    }

    public class QuizManager
    {
        private readonly IDataStorage<List<Quiz>> _storage;
        private readonly string _filePath;
        private readonly List<Quiz> _quizzes;
        private readonly Random _rng = new Random();

        private readonly List<string> _praisePhrases = new List<string>
        {
            "Гав-гав! Блестящий ответ, так держать!",
            "Молодчина! Отличное знание C#, горжусь тобой!",
            "Супер! Ты щёлкаешь эти вопросы как орешки!",
            "Красота! Код компилируется без единой ошибки!",
            "Идеально! Преподаватель точно оценит такой уровень!"
        };

        private readonly List<string> _supportPhrases = new List<string>
        {
            "Не расстраивайся! Ошибки бывают у каждого, идём дальше!",
            "Ничего страшного, на ошибках учатся. Следующий точно возьмёшь!",
            "Упс, баг в ответе! Но я в тебя верю, давай попробуем следующий вопрос!",
            "Бывает! Даже опытные разработчики иногда путаются в синтаксисе.",
            "Не сдавайся! Впереди ещё есть вопросы, чтобы набрать баллы!"
        };

        public event Action? QuizzesUpdated;
        public event Action<bool, string>? AnswerEvaluated;

        public IReadOnlyList<Quiz> Quizzes => _quizzes.AsReadOnly();

        public QuizManager(IDataStorage<List<Quiz>> storage, string filePath = "quizzes.json")
        {
            _storage = storage;
            _filePath = filePath;
            _quizzes = _storage.Load(_filePath);

            if (_quizzes.Count == 0)
            {
                SeedDefaultQuizzes();
            }
        }

        public void NotifyAnswerEvaluated(bool isCorrect)
        {
            string phrase = isCorrect
                ? _praisePhrases[_rng.Next(_praisePhrases.Count)]
                : _supportPhrases[_rng.Next(_supportPhrases.Count)];

            AnswerEvaluated?.Invoke(isCorrect, phrase);
        }

        public void AddQuestionToQuiz(string quizTitle, QuestionBase question)
        {
            var quiz = _quizzes.FirstOrDefault(q => q.Title.Equals(quizTitle.Trim(), StringComparison.OrdinalIgnoreCase));
            if (quiz == null)
            {
                quiz = new Quiz
                {
                    Title = quizTitle.Trim(),
                    Description = "Пользовательская викторина по C#"
                };
                _quizzes.Add(quiz);
            }

            quiz.Questions.Add(question);
            SaveChanges();
        }

        public void DeleteQuiz(Quiz quiz)
        {
            if (_quizzes.Remove(quiz))
            {
                SaveChanges();
            }
        }

        public void SaveChanges()
        {
            _storage.Save(_filePath, _quizzes);
            QuizzesUpdated?.Invoke();
        }

        private void SeedDefaultQuizzes()
        {
            _quizzes.AddRange(new List<Quiz>
            {
                new Quiz
                {
                    Title = "Основы синтаксиса C#",
                    Description = "Типы данных, циклы, массивы и базовые конструкции языка",
                    Questions = new List<QuestionBase>
                    {
                        new StandardQuestion
                        {
                            Text = "Какой тип данных в C# является значимым (value type)?",
                            Options = new List<string> { "string", "object", "int", "dynamic" },
                            CorrectOptionIndex = 2
                        },
                        new StandardQuestion
                        {
                            Text = "Какое ключевое слово запрещает наследование от класса в C#?",
                            Options = new List<string> { "static", "sealed", "private", "readonly" },
                            CorrectOptionIndex = 1
                        },
                        new HardQuestion
                        {
                            Text = "Чем отличается ключевое слово ref от out при передаче параметров в метод?",
                            Options = new List<string>
                            {
                                "ref требует инициализации переменной до передачи, а out — нет",
                                "out работает только со строками, а ref — только с числами",
                                "ref передаёт копию значения, а out — ссылку",
                                "Ничем, это полные синонимы"
                            },
                            CorrectOptionIndex = 0
                        }
                    }
                },
                new Quiz
                {
                    Title = "Принципы ООП в C#",
                    Description = "Инкапсуляция, наследование, полиморфизм и абстракция",
                    Questions = new List<QuestionBase>
                    {
                        new StandardQuestion
                        {
                            Text = "Какой принцип ООП позволяет скрыть внутреннюю реализацию класса от внешнего кода?",
                            Options = new List<string> { "Полиморфизм", "Наследование", "Инкапсуляция", "Композиция" },
                            CorrectOptionIndex = 2
                        },
                        new StandardQuestion
                        {
                            Text = "Какое ключевое слово используется в классе-наследнике для переопределения виртуального метода?",
                            Options = new List<string> { "virtual", "new", "override", "abstract" },
                            CorrectOptionIndex = 2
                        },
                        new HardQuestion
                        {
                            Text = "Сколько интерфейсов может реализовать один класс в C#?",
                            Options = new List<string> { "Только один", "Не более двух", "Сколько угодно", "Ни одного, если он уже наследует класс" },
                            CorrectOptionIndex = 2
                        }
                    }
                },
                new Quiz
                {
                    Title = "События, интерфейсы и WPF",
                    Description = "Делегаты, архитектура приложений и работа с интерфейсом в C#",
                    Questions = new List<QuestionBase>
                    {
                        new StandardQuestion
                        {
                            Text = "На основе какого механизма в C# построены события (event)?",
                            Options = new List<string> { "Массивы", "Делегаты", "Перечисления (enum)", "Атрибуты" },
                            CorrectOptionIndex = 1
                        },
                        new StandardQuestion
                        {
                            Text = "Какой язык разметки используется для создания пользовательского интерфейса в WPF?",
                            Options = new List<string> { "HTML", "XAML", "JSON", "CSS" },
                            CorrectOptionIndex = 1
                        },
                        new HardQuestion
                        {
                            Text = "Какой класс в WPF используется для запуска таймера, безопасно обновляющего элементы интерфейса?",
                            Options = new List<string> { "System.Threading.Timer", "DispatcherTimer", "Task.Delay", "Stopwatch" },
CorrectOptionIndex = 1
}
}
}
});
            SaveChanges();
        }
    }
}
