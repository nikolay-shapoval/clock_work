using System;
using UnityEngine;

namespace LastMinute
{
    public enum Client { Gagik, Nina, Gia, Seda, Astafiy }
    public enum Drawer { Springs, Keys, Hands, Screws, Axles, Glass, None }

    [Serializable]
    public struct Line
    {
        public string ru, en;
        public Line(string ru, string en) { this.ru = ru; this.en = en; }
        public string Text => WorkshopLanguage.Russian ? ru : en;
        public bool Empty => string.IsNullOrEmpty(en);
    }

    /// <summary>One authored profile per visitor, shared by intake, service and collection.
    /// No state from an individual shift is written to a profile.</summary>
    [Serializable]
    public sealed class CustomerProfile
    {
        public Client client;
        public Line owner, complaint, ask, reply, estimate, goodbye, symptom, work;
        public bool advance;
        [Min(1)] public int price;
        public VisitSound knock;
        public RepairKit kit;
        public VisitorController portrait;
        public Drawer supply, secondSupply = Drawer.None;
        [Min(1)] public int presses = 1;
        [Min(.05f)] public float period = 1;
        [Range(.05f,.5f)] public float tolerance = .25f;

        public Line Collection(string number) => client switch
        {
            Client.Gagik => new Line("Армен, я за своими. Готовы?", "Armen, I’m back. Are they ready?"),
            Client.Nina => new Line($"Я за часиками. Вот, номер {number}.", $"I’ve come for my watch. Here, number {number}."),
            Client.Gia => new Line($"Я же говорил, один круг. У меня {number}.", $"Told you, one round. I’m {number}."),
            Client.Seda => new Line($"Заказ {number}. Можно посмотреть?", $"Number {number}. May I have a look?"),
            _ => new Line($"Вот мой {number}. Будить будет?", $"Here’s {number}. Will it wake me up?")
        };
    }
}
