using System;
using System.Windows;

namespace HotelManagement
{
    public partial class CaptchaPuzzleWindow : Window
    {
        private int correctAnswer;
        private Random random = new Random();

        public CaptchaPuzzleWindow()
        {
            InitializeComponent();
            GeneratePuzzle();
        }

        private void GeneratePuzzle()
        {
            int num1 = random.Next(1, 10);
            int num2 = random.Next(1, 10);
            correctAnswer = num1 + num2;

            txtPuzzle.Text = $"{num1} + {num2} = ?";
            txtStatus.Text = "";

            // Сбрасываем выбор
            rbOption1.IsChecked = false;
            rbOption2.IsChecked = false;
            rbOption3.IsChecked = false;

            // Генерируем варианты ответов
            int correctPosition = random.Next(1, 4);

            if (correctPosition == 1)
            {
                rbOption1.Content = correctAnswer.ToString();
                rbOption2.Content = (correctAnswer + 1).ToString();
                rbOption3.Content = (correctAnswer - 1).ToString();
            }
            else if (correctPosition == 2)
            {
                rbOption1.Content = (correctAnswer + 1).ToString();
                rbOption2.Content = correctAnswer.ToString();
                rbOption3.Content = (correctAnswer - 1).ToString();
            }
            else
            {
                rbOption1.Content = (correctAnswer - 1).ToString();
                rbOption2.Content = (correctAnswer + 1).ToString();
                rbOption3.Content = correctAnswer.ToString();
            }
        }

        private void btnRefresh_Click(object sender, RoutedEventArgs e)
        {
            GeneratePuzzle();
        }

        private void btnVerify_Click(object sender, RoutedEventArgs e)
        {
            string selectedAnswer = "";

            if (rbOption1.IsChecked == true)
                selectedAnswer = rbOption1.Content.ToString();
            else if (rbOption2.IsChecked == true)
                selectedAnswer = rbOption2.Content.ToString();
            else if (rbOption3.IsChecked == true)
                selectedAnswer = rbOption3.Content.ToString();

            if (string.IsNullOrEmpty(selectedAnswer))
            {
                txtStatus.Text = "Выберите вариант ответа!";
                return;
            }

            if (selectedAnswer == correctAnswer.ToString())
            {
                this.DialogResult = true;
                this.Close();
            }
            else
            {
                txtStatus.Text = "Неверный ответ. Попробуйте еще раз.";
                GeneratePuzzle();
            }
        }
    }
}