namespace LastMinute.EditorBuild
{
    internal sealed partial class WorkshopBuilder
    {
        static CustomerProfile[] Profiles() => new[]
        {
            new CustomerProfile {
                client = Client.Gagik, owner = new Line("Гагик","Gagik"),
                price = 150, advance = true, supply = Drawer.Axles,
                knock = VisitSound.Knock, period = 2.8f,
                symptom = new Line("Карманные, стоят","Pocket, stopped"),
                work = new Line("Колесо с осью","Wheel and axle"),
                ask = new Line("Гагик, ты чего так стучишь?","Gagik, what’s all that banging?"),
                complaint = new Line("Не идут. Нужны срочно.","It stopped. I need it urgently."),
                goodbye = new Line("Вот. Теперь как раньше.","There. Just like it used to sound.")
            },
            new CustomerProfile {
                client = Client.Nina, owner = new Line("Нина Павловна","Nina Pavlovna"),
                price = 50, supply = Drawer.Springs,
                knock = VisitSound.SoftKnock, period = 1.4f, tolerance = .25f,
                symptom = new Line("Овальные, ремешок","Oval, strap loose"),
                work = new Line("Шпилька","Spring bar"),
                complaint = new Line("За рукав зацепила. Хорошо, в снег не упали.","Caught it on my sleeve. Lucky it didn’t fall in the snow."),
                ask = new Line("На чьё имя выписать?","What name shall I put down?"),
                reply = new Line("Нина Павловна. Можно просто Нина.","Nina Pavlovna. Just Nina is fine."),
                estimate = new Line("Нина Павловна, пятьдесят рублей. Ремешок ваш оставим.","Fifty rubles, Nina Pavlovna. We’ll keep your strap."),
                goodbye = new Line("Теперь хоть пальто надевай спокойно.","Now I can put my coat on without worrying.")
            },
            new CustomerProfile {
                client = Client.Gia, owner = new Line("Гия","Gia"),
                price = 100, supply = Drawer.Screws,
                knock = VisitSound.DriverKnock, presses = 5, period = 1.2f,
                symptom = new Line("Электронные, гаснут","Digital, goes blank"),
                work = new Line("Винт прижима","Clamp screw"),
                complaint = new Line("Видишь? Пока жму, работают. Мне что, так и ездить?","See? It works while I press here. How am I meant to drive like this?"),
                ask = new Line("Как записать?","What’s the name?"),
                reply = new Line("Гия. Я ещё круг сделаю и зайду.","Gia. I’ll be back after my next run."),
                estimate = new Line("Сотня, Гия. Крышку тоже подтяну.","A hundred, Gia. I’ll tighten the back too."),
                goodbye = new Line("Ага. Теперь сами.","Aha. Runs on its own now.")
            },
            new CustomerProfile {
                client = Client.Seda, owner = new Line("Седа","Seda"),
                price = 200, supply = Drawer.Hands, secondSupply = Drawer.Glass,
                knock = VisitSound.DoubleKnock, presses = 4, period = .5f,
                symptom = new Line("Гранёные, заедают","Faceted, catches"),
                work = new Line("Стекло, стрелка","Crystal and hand"),
                complaint = new Line("Уронила на плитку. Стекло я вижу. А почему каждый раз на половине встают?","Dropped it on the tiles. I can see the crack. Why does it always stop at half past?"),
                ask = new Line("Имя для квитанции?","Name for the receipt?"),
                reply = new Line("Седа. Только циферблат оставьте, пожалуйста.","Seda. Please keep the original dial."),
                estimate = new Line("Циферблат останется. За всё двести.","I’ll keep the dial. Two hundred all in."),
                goodbye = new Line("Родной циферблат. Я сразу вижу.","The original dial. I can tell.")
            },
            new CustomerProfile {
                client = Client.Astafiy, owner = new Line("Астафий","Astafiy"),
                price = 100, supply = Drawer.Keys,
                knock = VisitSound.HeavyKnock, presses = 3, period = .8f, tolerance = .2f,
                symptom = new Line("Будильник молчит","Alarm won’t ring"),
                work = new Line("Барашек звонка","Alarm key"),
                complaint = new Line("Часы идут. А просыпаюсь я теперь по соседскому будильнику.","Clock’s fine. It’s my neighbour’s alarm that wakes me up these days."),
                ask = new Line("Для кого записать?","Who’s it for?"),
                reply = new Line("Астафий. И пусть звонит без двадцати семь, если можно.","Astafiy. Twenty to seven, if you could."),
                estimate = new Line("На шесть сорок. Сто рублей.","Six forty. A hundred rubles."),
                goodbye = new Line("Хватит, хватит. Я уже проснулся.","Enough, enough. I’m awake.")
            }
        };
    }
}
