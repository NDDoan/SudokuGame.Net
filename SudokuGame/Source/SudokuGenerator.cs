using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SudokuGame.Source
{
    public class SudokuGenerator
    {
        private int[,] board;
        private Random random = new Random();
        private int solutionCount = 0;

        public SudokuGenerator()
        {
            board = new int[9, 9];
        }

        public int[,] GetBoard()
        {
            return board;
        }

        public void GenerateBoard()
        {
            ClearBoard();
            SolveBoard(0, 0); // Tạo ra một bảng đã giải đầy đủ
        }

        public void MakePuzzle(int difficulty)
        {
            int cellsToRemove;
            switch (difficulty)
            {
                case 1: cellsToRemove = 45; break; // Dễ
                case 2: cellsToRemove = 50; break; // Trung bình
                case 3: cellsToRemove = 55; break; // Khó
                case 4: cellsToRemove = 60; break; // Cực khó
                default: cellsToRemove = 45; break;
            }

            RemoveNumbers(cellsToRemove);
        }

        private void ClearBoard()
        {
            for (int i = 0; i < 9; i++)
            {
                for (int j = 0; j < 9; j++)
                {
                    board[i, j] = 0;
                }
            }
        }

        private bool SolveBoard(int row, int col)
        {
            if (row == 9)
            {
                return true;
            }

            int nextRow = col == 8 ? row + 1 : row;
            int nextCol = col == 8 ? 0 : col + 1;

            if (board[row, col] != 0)
            {
                return SolveBoard(nextRow, nextCol);
            }

            var numbers = Enumerable.Range(1, 9).OrderBy(x => random.Next()).ToList();
            foreach (int number in numbers)
            {
                // Gọi IsSafe trên bảng hiện tại (this.board)
                if (IsSafe(this.board, row, col, number))
                {
                    board[row, col] = number;
                    if (SolveBoard(nextRow, nextCol))
                    {
                        return true;
                    }
                    board[row, col] = 0; // Backtrack
                }
            }
            return false;
        }

        // Phương thức kiểm tra an toàn tổng quát, dùng cho cả sinh bảng và kiểm tra trong game
        public bool IsSafe(int[,] boardToCheck, int row, int col, int number)
        {
            // Kiểm tra hàng và cột
            for (int i = 0; i < 9; i++)
            {
                if (boardToCheck[row, i] == number || boardToCheck[i, col] == number)
                {
                    return false;
                }
            }

            // Kiểm tra khối 3x3
            int startRow = row - row % 3;
            int startCol = col - col % 3;
            for (int i = 0; i < 3; i++)
            {
                for (int j = 0; j < 3; j++)
                {
                    if (boardToCheck[i + startRow, j + startCol] == number)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private void RemoveNumbers(int count)
        {
            int cellsRemoved = 0;
            var cells = Enumerable.Range(0, 81).OrderBy(x => random.Next()).ToList();
            int cellIndex = 0;

            while (cellsRemoved < count && cellIndex < 81)
            {
                int r = cells[cellIndex] / 9;
                int c = cells[cellIndex] % 9;
                cellIndex++;

                if (board[r, c] != 0)
                {
                    int temp = board[r, c];
                    board[r, c] = 0; // Thử xóa

                    // Kiểm tra tính duy nhất
                    solutionCount = 0;
                    int[,] tempBoard = (int[,])board.Clone();
                    CountSolutions(tempBoard, 0, 0);

                    if (solutionCount == 1) // CHỈ cho phép xóa nếu lời giải là DUY NHẤT
                    {
                        cellsRemoved++;
                    }
                    else
                    {
                        board[r, c] = temp; // Khôi phục lại nếu có 0 hoặc >1 lời giải
                    }
                }
            }
        }

        // Hàm giải chỉ để kiểm tra khả giải (chạy trên tempBoard)
        private bool SolveBoardCheck(int[,] boardToSolve, int row, int col)
        {
            if (row == 9) return true;

            int nextRow = col == 8 ? row + 1 : row;
            int nextCol = col == 8 ? 0 : col + 1;

            if (boardToSolve[row, col] != 0) return SolveBoardCheck(boardToSolve, nextRow, nextCol);

            for (int number = 1; number <= 9; number++)
            {
                if (IsSafe(boardToSolve, row, col, number))
                {
                    boardToSolve[row, col] = number;
                    if (SolveBoardCheck(boardToSolve, nextRow, nextCol)) return true;
                    boardToSolve[row, col] = 0;
                }
            }
            return false;
        }

        private void CountSolutions(int[,] boardToCheck, int row, int col)
        {
            if (row == 9)
            {
                solutionCount++;
                return;
            }

            int nextRow = col == 8 ? row + 1 : row;
            int nextCol = col == 8 ? 0 : col + 1;

            if (boardToCheck[row, col] != 0)
            {
                CountSolutions(boardToCheck, nextRow, nextCol);
                return;
            }

            for (int number = 1; number <= 9 && solutionCount < 2; number++) // Dừng khi count >= 2
            {
                if (IsSafe(boardToCheck, row, col, number))
                {
                    boardToCheck[row, col] = number;
                    CountSolutions(boardToCheck, nextRow, nextCol);
                    boardToCheck[row, col] = 0; // Backtrack
                }
            }
        }

    }
}