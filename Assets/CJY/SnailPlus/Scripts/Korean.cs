namespace SnailPlus
{
    public static class Korean
    {
        /// 받침이 있으면 "을", 없으면 "를"을 붙인다.
        public static string Object(string word) => word + (EndsClosed(word) ? "을" : "를");
        public static string Subject(string word) => word + (EndsClosed(word) ? "이" : "가");
        /// 받침이 있으면 "이랑", 없으면 "랑"을 붙인다.
        public static string With(string word) => word + (EndsClosed(word) ? "이랑" : "랑");

        /// 받침이 있으면 "이나", 없으면 "나"를 붙인다.
        public static string Or(string word) => word + (EndsClosed(word) ? "이나" : "나");

        static bool EndsClosed(string word)
        {
            char last = word.Length > 0 ? word[word.Length - 1] : ' ';
            return last >= '가' && last <= '힣' && (last - '가') % 28 != 0;
        }
    }
}
