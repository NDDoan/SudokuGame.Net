using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.VisualBasic;
using SudokuGame.Source;

namespace SudokuGame
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private SudokuGamePlay game;
        private TextBox[,] sudokuCells = new TextBox[9, 9];
        private DispatcherTimer timer;

        public MainWindow()
        {
            InitializeComponent();
            // Đảm bảo bạn đã thêm Reference thư viện Microsoft.VisualBasic
            game = new SudokuGamePlay();
            InitializeGrid();
            timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromSeconds(1);
            timer.Tick += Timer_Tick;

            // Bắt đầu bằng việc hỏi độ khó
            PromptDifficulty();
        }

        private void InitializeGrid()
        {
            if (SudokuMainGrid == null) return;

            SudokuMainGrid.Children.Clear();

            for (int i = 0; i < 9; i++)
            {
                for (int j = 0; j < 9; j++)
                {
                    var cell = new TextBox();
                    cell.Style = (Style)this.FindResource("SudokuCell");

                    // Logic tùy chỉnh Border để tạo hiệu ứng khối 3x3
                    Thickness borderThickness = new Thickness(1);
                    if (i % 3 == 0) borderThickness.Top = 3;
                    if (j % 3 == 0) borderThickness.Left = 3;

                    if (i == 8) borderThickness.Bottom = 3;
                    if (j == 8) borderThickness.Right = 3;

                    cell.BorderThickness = borderThickness;
                    cell.BorderBrush = Brushes.Black;

                    Grid.SetRow(cell, i);
                    Grid.SetColumn(cell, j);

                    cell.PreviewTextInput += Cell_PreviewTextInput;
                    cell.TextChanged += Cell_TextChanged;

                    SudokuMainGrid.Children.Add(cell);
                    sudokuCells[i, j] = cell;
                }
            }
        }

        // Hộp thoại chọn độ khó
        private void PromptDifficulty()
        {
            string input = Interaction.InputBox(
                "Chọn độ khó (1: Dễ, 2: Thường, 3: Khó, 4: Cực khó):",
                "Bắt đầu trò chơi mới",
                "2"
            );

            if (int.TryParse(input, out int difficulty) && difficulty >= 1 && difficulty <= 4)
            {
                NewGame(difficulty);
            }
            else if (!string.IsNullOrEmpty(input))
            {
                MessageBox.Show("Độ khó không hợp lệ. Mặc định là Thường (2).");
                NewGame(2);
            }
        }

        private void NewGame(int difficulty)
        {
            game.NewGame(difficulty);
            UpdateUI();
            timer.Start();
        }

        private void NewGameButton_Click(object sender, RoutedEventArgs e)
        {
            PromptDifficulty();
        }

        private void UpdateUI()
        {
            for (int i = 0; i < 9; i++)
            {
                for (int j = 0; j < 9; j++)
                {
                    var cell = sudokuCells[i, j];
                    int value = game.CurrentBoard[i, j];

                    if (game.IsOriginalCell(i, j))
                    {
                        // Lấy giá trị từ bảng câu đố ban đầu
                        cell.Text = game.InitialPuzzleBoard[i, j].ToString();
                        cell.IsReadOnly = true;
                        cell.FontWeight = FontWeights.Bold;
                        cell.Foreground = Brushes.Black;
                        cell.Background = Brushes.LightGray;
                    }
                    else
                    {
                        cell.Text = (value != 0) ? value.ToString() : string.Empty;
                        cell.IsReadOnly = false;
                        cell.FontWeight = FontWeights.Normal;
                        cell.Foreground = Brushes.Blue;
                        cell.Background = Brushes.White;
                    }
                }
            }
        }

        private void Cell_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            if (!char.IsDigit(e.Text, 0) || e.Text == "0" || (sender as TextBox).Text.Length > 0)
            {
                e.Handled = true;
            }
        }

        private void Cell_TextChanged(object sender, TextChangedEventArgs e)
        {
            var cell = (TextBox)sender;
            if (!cell.IsFocused || cell.IsReadOnly) return;

            var row = Grid.GetRow(cell);
            var col = Grid.GetColumn(cell);

            if (int.TryParse(cell.Text, out int value) && value >= 1 && value <= 9)
            {
                game.MakeMove(row, col, value);

                // Kiểm tra tính chính xác bằng cách so sánh với bảng giải
                if (game.GetHint(row, col) == value)
                {
                    cell.Foreground = Brushes.Blue;
                }
                else
                {
                    cell.Foreground = Brushes.Red; // Tô màu đỏ nếu sai
                }
            }
            else
            {
                game.MakeMove(row, col, 0);
                cell.Foreground = Brushes.Gray;
            }

            if (game.IsSolved())
            {
                CheckButton_Click(null, null);
            }
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            TimeTextBlock.Text = TimeSpan.FromSeconds(game.ElapsedTimeInSeconds).ToString(@"mm\:ss");
        }

        private void CheckButton_Click(object sender, RoutedEventArgs e)
        {
            if (game.IsSolved())
            {
                MessageBox.Show("Chúc mừng! Bạn đã giải thành công!", "Chiến thắng", MessageBoxButton.OK, MessageBoxImage.Information);
                timer.Stop();
            }
            else
            {
                MessageBox.Show("Chưa giải được! Vui lòng kiểm tra lại các ô bị đánh dấu đỏ hoặc còn trống.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void HintButton_Click(object sender, RoutedEventArgs e)
        {
            for (int i = 0; i < 9; i++)
            {
                for (int j = 0; j < 9; j++)
                {
                    if (!game.IsOriginalCell(i, j) && game.CurrentBoard[i, j] == 0)
                    {
                        int hintValue = game.GetHint(i, j);
                        if (hintValue != 0)
                        {
                            game.MakeMove(i, j, hintValue);
                            sudokuCells[i, j].Text = hintValue.ToString();
                            sudokuCells[i, j].Foreground = Brushes.Green;
                            return;
                        }
                    }
                }
            }
            MessageBox.Show("Không còn ô trống nào để gợi ý!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void SolveButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Chức năng Giải đang được phát triển...", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}