using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SudokuGame.Source
{
    public class SudokuGamePlay
    {
        // Bảng đã giải hoàn chỉnh
        private int[,] solutionBoard;
        // Bảng câu đố ban đầu (dùng để xác định các ô cố định)
        private int[,] initialPuzzleBoard;
        private int[,] currentBoard;
        private SudokuGenerator generator;
        private Stopwatch stopwatch;

        public int Score { get; private set; } // Chỉ cho phép set bên trong class
        public int TotalSeconds { get; set; }  // Dùng để đồng bộ với DispatcherTimer

        public int[,] CurrentBoard => currentBoard;
        public int[,] InitialPuzzleBoard => initialPuzzleBoard;
        public long ElapsedTimeInSeconds => TotalSeconds;

        public SudokuGamePlay()
        {
            generator = new SudokuGenerator();
            stopwatch = new Stopwatch();
        }

        public void NewGame(int difficulty)
        {
            generator.GenerateBoard();
            solutionBoard = (int[,])generator.GetBoard().Clone();

            generator.MakePuzzle(difficulty);

            initialPuzzleBoard = (int[,])generator.GetBoard().Clone();
            currentBoard = (int[,])initialPuzzleBoard.Clone();

            // KHỞI TẠO ĐIỂM SỐ VÀ THỜI GIAN
            Score = 0;
            TotalSeconds = 0;

            stopwatch.Restart();
        }

        // PHƯƠNG THỨC CỘNG/TRỪ ĐIỂM CÔNG KHAI (KHẮC PHỤC LỖI CS0272)
        public void AddScore(int amount)
        {
            Score += amount;
            if (Score < 0) Score = 0; // Đảm bảo điểm không âm
        }

        public bool IsOriginalCell(int row, int col)
        {
            return initialPuzzleBoard[row, col] != 0;
        }

        public bool MakeMove(int row, int col, int value)
        {
            if (IsOriginalCell(row, col))
            {
                return false;
            }
            currentBoard[row, col] = value;
            return true;
        }

        public bool IsSolved()
        {
            for (int row = 0; row < 9; row++)
            {
                for (int col = 0; col < 9; col++)
                {
                    // Kiểm tra cả ô trống VÀ giá trị sai
                    if (currentBoard[row, col] == 0 || currentBoard[row, col] != solutionBoard[row, col])
                    {
                        return false;
                    }
                }
            }
            stopwatch.Stop();
            return true;
        }

        public void ResetBoard()
        {
            currentBoard = (int[,])initialPuzzleBoard.Clone();
        }

        public int GetHint(int row, int col)
        {
            return solutionBoard[row, col];
        }
    }
}