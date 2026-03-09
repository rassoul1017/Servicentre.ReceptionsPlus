namespace Servicentre.ReceptionsPlus.App {
    public class SelectableItem<T>(T item) {
        public bool Selected { get; set; }
        public T Item { get; set; } = item;
    }
}
