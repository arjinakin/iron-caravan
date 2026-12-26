using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    public interface IScreen
    {
        void Show();
        void Hide();
    }

    /// <summary>Açık ekranların yığını: "Geri" her zaman bir önceki ekrana döner. Bütün işlemler O(1).</summary>
    public sealed class UIScreenStack
    {
        readonly ArrayStack<IScreen> screens = new ArrayStack<IScreen>();

        public int Count => screens.Count;

        public void Open(IScreen screen)
        {
            if (screens.Count > 0) screens.Peek().Hide();
            screens.Push(screen);
            screen.Show();
        }

        /// <summary>Üstteki ekranı kapatır, altındakini gösterir. Açık ekran yoksa false döner.</summary>
        public bool Back()
        {
            if (screens.Count == 0) return false;
            screens.Pop().Hide();
            if (screens.Count > 0) screens.Peek().Show();
            return true;
        }
    }
}
