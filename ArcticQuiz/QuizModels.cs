using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ArcticQuiz
{
    [JsonDerivedType(typeof(StandardQuestion), typeDiscriminator: "standard")]
    [JsonDerivedType(typeof(BonusQuestion), typeDiscriminator: "bonus")]
    public abstract class QuestionBase
    {
        public string Text { get; set; } = string.Empty;
        public List<string> Options { get; set; } = new List<string>();
        public int CorrectOptionIndex { get; set; }

        public abstract int Points { get; }
        public abstract string DifficultyLabel { get; }

        public bool CheckAnswer(int selectedIndex)
        {
            return selectedIndex == CorrectOptionIndex;
        }
    }

    public class StandardQuestion : QuestionBase
    {
        public override int Points => 1;
        public override string DifficultyLabel => "Базовый (1 балл)";
    }

    public class BonusQuestion : QuestionBase
    {
        public override int Points => 2;
        public override string DifficultyLabel => "Повышенный (2 балла)";
    }

    public class Quiz
    {
        public string Title { get; set; } = string.Empty;
        public List<QuestionBase> Questions { get; set; } = new List<QuestionBase>();

        public override string ToString()
        {
            return $"{Title} ({Questions.Count} вопр.)";
        }
    }

    public interface IDataStorage<T>
    {
        void Save(string path, T data);
        T Load(string path);
    }

    public class JsonQuizStorage : IDataStorage<List<Quiz>>
    {
        private readonly JsonSerializerOptions _options = new JsonSerializerOptions
        {
            WriteIndented = true
        };

        public void Save(string path, List<Quiz> data)
        {
            string json = JsonSerializer.Serialize(data, _options);
            File.WriteAllText(path, json);
        }

        public List<Quiz> Load(string path)
        {
            if (!File.Exists(path))
                return new List<Quiz>();

            string json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<List<Quiz>>(json, _options) ?? new List<Quiz>();
        }
    }

    public class QuizManager
    {
        private readonly List<Quiz> _quizzes;
        private readonly IDataStorage<List<Quiz>> _storage;
        private readonly string _filePath;
        private readonly Random _rng = new Random();

        private readonly List<string> _supportPhrases = new List<string>
        {
            "Гав! Не расстраивайся, даже профессионалы иногда путаются в теории!",
            "Ошибаться — это нормально! Зато теперь точно запомнишь!",
            "Почти угадал! Давай соберёмся на следующем вопросе!",
            "Хвост пистолетом! На ошибках строится лучший код!",
            "Ничего страшного! Я в тебя верю, погнали дальше!"
        };

        public event Action? QuizzesUpdated;
        public event Action<string>? WrongAnswerMade;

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

        public void NotifyWrongAnswer()
        {
            string phrase = _supportPhrases[_rng.Next(_supportPhrases.Count)];
            WrongAnswerMade?.Invoke(phrase);
        }

        public void AddQuestionToQuiz(string quizTitle, QuestionBase question)
        {
            var quiz = _quizzes.Find(q => q.Title.Equals(quizTitle, StringComparison.OrdinalIgnoreCase));
            if (quiz == null)
            {
                quiz = new Quiz { Title = quizTitle };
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

        private void SaveChanges()
        {
            _storage.Save(_filePath, _quizzes);
            QuizzesUpdated?.Invoke();
        }

        private void SeedDefaultQuizzes()
        {
            var oopQuiz = new Quiz { Title = "1. Принципы ООП в C#" };
            oopQuiz.Questions.Add(new StandardQuestion
            {
                Text = "Какое ключевое слово используется для наследования класса в C#?",
                Options = new List<string> { "extends", "inherits", ":", "implements" },
                CorrectOptionIndex = 2
            });
            oopQuiz.Questions.Add(new StandardQuestion
            {
                Text = "Какой модификатор доступа скрывает поле класса от всех внешних классов?",
                Options = new List<string> { "public", "private", "internal", "protected" },
                CorrectOptionIndex = 1
            });
            oopQuiz.Questions.Add(new BonusQuestion
            {
                Text = "Какой модификатор запрещает создание экземпляров базового класса через new?",
                Options = new List<string> { "static", "abstract", "sealed", "virtual" },
                CorrectOptionIndex = 1
            });
            oopQuiz.Questions.Add(new StandardQuestion
            {
                Text = "Сколько базовых классов может наследовать один класс в C#?",
                Options = new List<string> { "Только один", "Два", "Сколько угодно", "Ни одного" },
                CorrectOptionIndex = 0
            });
            oopQuiz.Questions.Add(new BonusQuestion
            {
                Text = "Какое слово позволяет переопределить виртуальный метод в классе-наследнике?",
                Options = new List<string> { "virtual", "new", "override", "abstract" },
                CorrectOptionIndex = 2
            });

            var eventsQuiz = new Quiz { Title = "2. Интерфейсы и события" };
            eventsQuiz.Questions.Add(new StandardQuestion
            {
                Text = "Что может содержать интерфейс в классическом C#?",
                Options = new List<string> { "Поля данных", "Конструкторы", "Сигнатуры методов и свойств", "Статические поля" },
                CorrectOptionIndex = 2
            });
            eventsQuiz.Questions.Add(new StandardQuestion
            {
                Text = "Какой оператор используется для подписки метода на событие?",
                Options = new List<string> { "=", "+=", "==", "->" },
                CorrectOptionIndex = 1
            });
            eventsQuiz.Questions.Add(new BonusQuestion
            {
                Text = "Зачем при вызове события пишут MyEvent?.Invoke() вместо MyEvent.Invoke()?",
                Options = new List<string> { "Для ускорения работы", "Чтобы избежать NullReferenceException без подписчиков", "Для асинхронного вызова", "Для очистки памяти" },
                CorrectOptionIndex = 1
            });
            eventsQuiz.Questions.Add(new StandardQuestion
            {
                Text = "Сколько интерфейсов может реализовать один класс в C#?",
                Options = new List<string> { "Только один", "Не более трёх", "Сколько угодно через запятую", "Ни одного" },
                CorrectOptionIndex = 2
            });
            eventsQuiz.Questions.Add(new BonusQuestion
            {
                Text = "Какое ключевое слово запрещает внешним классам вызывать событие напрямую?",
                Options = new List<string> { "delegate", "event", "readonly", "sealed" },
                CorrectOptionIndex = 1
            });

            var advancedQuiz = new Quiz { Title = "3. Исключения, JSON и NUnit" };
            advancedQuiz.Questions.Add(new StandardQuestion
            {
                Text = "Какой блок конструкции try-catch выполняется всегда независимо от ошибки?",
                Options = new List<string> { "catch", "throw", "finally", "default" },
                CorrectOptionIndex = 2
            });
            advancedQuiz.Questions.Add(new StandardQuestion
            {
                Text = "Какой класс в System.Text.Json используется для сериализации объектов?",
                Options = new List<string> { "JsonConvert", "JsonSerializer", "XmlSerializer", "BinaryFormatter" },
                CorrectOptionIndex = 1
            });
            advancedQuiz.Questions.Add(new BonusQuestion
            {
                Text = "Какой атрибут NUnit ставится над классом с модульными тестами?",
                Options = new List<string> { "[Test]", "[TestCase]", "[TestFixture]", "[SetUp]" },
                CorrectOptionIndex = 2
            });
            advancedQuiz.Questions.Add(new StandardQuestion
            {
                Text = "Как правильно сравнивать два объекта класса без переопределённого Equals в тестах?",
                Options = new List<string> { "Через оператор ==", "Через Assert.AreEqual(a, b)", "Через строковое представление .ToString()", "Через GetHashCode()" },
                CorrectOptionIndex = 2
            });
            advancedQuiz.Questions.Add(new BonusQuestion
            {
                Text = "Почему вызов метода внутри Assert.Throws оборачивают в лямбду () => method()?",
                Options = new List<string> { "Чтобы исключение перехватил Assert, а не упал сам тест", "Для передачи по ссылке", "Иначе код не скомпилируется", "Для работы с async" },
                CorrectOptionIndex = 0
            });

            _quizzes.Add(oopQuiz);
            _quizzes.Add(eventsQuiz);
            _quizzes.Add(advancedQuiz);
            _storage.Save(_filePath, _quizzes);
        }
    }
}
