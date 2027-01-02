using System;
using System.Collections.Generic;

namespace MyriadCreation.Core.Contracts.Console
{
    /// <summary>
    /// 固定容量的控制台输入历史环形缓冲；忽略空白与连续重复输入。
    /// 索引 0 为最旧、Count-1 为最新；UI 的上/下键由该序列自行移动。
    /// </summary>
    public sealed class ConsoleHistory
    {
        private readonly string[] _buffer;
        private int _count;
        private int _next;

        public ConsoleHistory(int capacity = 100)
        {
            if (capacity < 1)
            {
                throw new ArgumentOutOfRangeException("capacity");
            }
            _buffer = new string[capacity];
        }

        public int Capacity
        {
            get { return _buffer.Length; }
        }

        public int Count
        {
            get { return _count; }
        }

        public void Add(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return;
            }
            string value = input.Trim();
            if (_count > 0 && string.Equals(Last, value, StringComparison.Ordinal))
            {
                return;
            }
            _buffer[_next] = value;
            _next = (_next + 1) % _buffer.Length;
            if (_count < _buffer.Length)
            {
                _count++;
            }
        }

        public string Last
        {
            get
            {
                if (_count == 0)
                {
                    return null;
                }
                int index = (_next - 1 + _buffer.Length) % _buffer.Length;
                return _buffer[index];
            }
        }

        public string Get(int index)
        {
            if (index < 0 || index >= _count)
            {
                throw new ArgumentOutOfRangeException("index");
            }
            int start = (_next - _count + _buffer.Length) % _buffer.Length;
            return _buffer[(start + index) % _buffer.Length];
        }

        public IReadOnlyList<string> Entries
        {
            get
            {
                var result = new List<string>(_count);
                int start = (_next - _count + _buffer.Length) % _buffer.Length;
                for (int i = 0; i < _count; i++)
                {
                    result.Add(_buffer[(start + i) % _buffer.Length]);
                }
                return result;
            }
        }

        public void Clear()
        {
            Array.Clear(_buffer, 0, _buffer.Length);
            _count = 0;
            _next = 0;
        }
    }
}
