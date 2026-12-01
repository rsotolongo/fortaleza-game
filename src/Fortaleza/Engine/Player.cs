using System.Globalization;
using Fortaleza.Engine.Links;
using Fortaleza.Localization;

namespace Fortaleza.Engine;

internal sealed class Player(Room start) : LivingThing(new("jugador", "player"), new(string.Empty, string.Empty), 0)
{
    private const string _complete2 = "Complete";
    private const string _notInBag2 = "NotInBag";

    public Room CurrentRoom { get; private set; } = start;
    public Inventory Bag { get; } = new();
    public int VisitCount { get; private set; }

    public override bool Die(string weapon)
    {
        if (Dead)
        {
            return false;
        }

        base.Die(weapon);
        Output(Localizer.Msg("Dying"));
        return true;
    }

    public void Go(Room next)
    {
        if (Dead)
        {
            return;
        }

        CurrentRoom = next;
        if (next.Visited)
        {
            return;
        }

        next.Visited = true;
        VisitCount++;
    }

    public void Look()
    {
        if (Dead || !Visible)
        {
            return;
        }

        Output(Localizer.Msg("YouAreIn") + CurrentRoom.Name.Get() + ".");
        Output(CurrentRoom.Description.Get());
        Output(Localizer.Msg("RoomContains"));
        CurrentRoom.Describe();
    }

    public void See(string what)
    {
        if (Dead)
        {
            return;
        }

        if (string.IsNullOrEmpty(what))
        {
            Output(Localizer.Msg("WhatSee"));
            return;
        }

        Thing? thing = CurrentRoom.Get(what) ?? Bag.Get(what);
        Output(thing is not null
            ? thing.Image()
            : Localizer.Msg("ThereIsNo") + what + Localizer.Msg("InTheRoom") + Localizer.Msg("AlsoNotInBag"));
    }

    public void Take(string what)
    {
        if (Dead)
        {
            return;
        }

        Thing? thing = CurrentRoom.Get(what);
        if (thing is null)
        {
            Output(!string.IsNullOrEmpty(what)
                ? Localizer.Msg("ThereIsNo") + what + Localizer.Msg("InTheRoom")
                : Localizer.Msg(_complete2));
            return;
        }

        if (!Bag.CanAdd(thing.Weight))
        {
            Output(Localizer.Msg(thing.Weight > Engine.Inventory.LWeight ? "CantCarry" : "TooHeavy"));
            return;
        }

        Bag.Children.Add(CurrentRoom.Take(what)!);
        Output(Localizer.Msg("Ok"));
    }

    public void LeaveItem(string what)
    {
        if (Dead)
        {
            return;
        }

        Thing? thing = Bag.Take(what);
        if (thing is null)
        {
            Output(!string.IsNullOrEmpty(what)
                ? Quoted(what) + Localizer.Msg(_notInBag2)
                : Localizer.Msg(_complete2));
            return;
        }

        CurrentRoom.Children.Add(thing);
        Output(Localizer.Msg("Ok"));
    }

    public void LeaveAll()
    {
        if (Bag.IsEmpty)
        {
            Output(Localizer.Msg("BagEmpty"));
            return;
        }

        CurrentRoom.Children.AddRange(Bag.Children);
        Bag.Children.Clear();
        Output(Localizer.Msg("DropAll"));
    }

    public void Walk(string door)
    {
        if (Dead)
        {
            return;
        }

        Thing? thing = CurrentRoom.Get(door);
        if (thing is null)
        {
            Output(!string.IsNullOrEmpty(door)
                ? Localizer.Msg("ThereIsNo") + door + Localizer.Msg("InTheRoom")
                : Localizer.Msg(_complete2));
            return;
        }

        if (thing is not Link link)
        {
            Output(Localizer.Msg("CantOpenThis"));
            return;
        }

        Room? next = link.GetDest();
        if (next is null)
        {
            Output(Localizer.Msg("Ouch"));
            Output(Localizer.Msg("TryOpenFirst"));
            return;
        }

        Go(next);
        link.Pass(Bag);
    }

    public void OpenDoor(string door, string key)
    {
        if (Dead)
        {
            return;
        }

        if (!string.IsNullOrEmpty(key))
        {
            Output(Localizer.Msg("MagicWords"));
            Output(key + "!!!");
        }

        CurrentRoom.OpenDoor(door, key);
    }

    public void Kill(string who, string weapon)
    {
        if (Dead)
        {
            return;
        }

        Thing? target = CurrentRoom.Get(who);
        if (target is null)
        {
            Output(!string.IsNullOrEmpty(who)
                ? Quoted(who) + Localizer.Msg("NotHere")
                : Localizer.Msg(_complete2));
            return;
        }

        if (target is not (Troll or Guard) || target is not LivingThing living)
        {
            Output(Localizer.Msg("CantKillInanimate"));
            return;
        }

        if (!string.IsNullOrEmpty(weapon) && Bag.Get(weapon) is null)
        {
            Output(Quoted(weapon) + Localizer.Msg(_notInBag2));
            return;
        }

        if (!living.Die(weapon))
        {
            return;
        }

        CurrentRoom.Children.Remove(target);
    }

    public void Give(string what, string who)
    {
        if (Bag.IsEmpty)
        {
            Output(Localizer.Msg("BagEmpty"));
            return;
        }

        Thing? target = CurrentRoom.Get(who);
        if (target is null)
        {
            Output(!string.IsNullOrEmpty(who)
                ? Quoted(who) + Localizer.Msg("NotHere")
                : Localizer.Msg("WhosGift"));
            return;
        }

        if (target is not Troll troll)
        {
            Output(Localizer.Msg("GiftRejected"));
            return;
        }

        if (Bag.Take(what) is not Item gift)
        {
            Output(Quoted(what) + Localizer.Msg(_notInBag2));
            return;
        }

        troll.Accept(gift);
    }

    public void Ask(string who)
    {
        if (Dead)
        {
            return;
        }

        Thing? target = CurrentRoom.Get(who);
        if (target is null)
        {
            Output(!string.IsNullOrEmpty(who)
                ? Quoted(who) + Localizer.Msg("NotHere")
                : Localizer.Msg(_complete2));
            return;
        }

        if (target is (Troll or Guard) and LivingThing living)
        {
            living.Speak();
        }
        else
        {
            Output(Localizer.Msg("TalkingAlone"));
        }
    }

    public void Break(string what, string with)
    {
        if (string.IsNullOrEmpty(with) || Bag.Get(with) is not null)
        {
            CurrentRoom.BreakThing(what, with);
        }
        else
        {
            Output(Quoted(with) + Localizer.Msg(_notInBag2));
        }
    }

    public void Weigh(string what)
    {
        if (Bag.Get("Balanza") is null)
        {
            Output(Localizer.Msg("NoScale"));
            return;
        }

        Thing? thing = Bag.Get(what) ?? CurrentRoom.Get(what);
        if (thing is null)
        {
            Output(string.IsNullOrEmpty(what)
                ? Localizer.Msg(_complete2)
                : Localizer.Msg("WeighThereIsNo") + what + Localizer.Msg("WeighNotHere"));
            return;
        }

        if (thing is not Item item || item.Weight > Engine.Inventory.LWeight)
        {
            Output(Localizer.Msg("WeighCrazy"));
            return;
        }

        if (StringHelper.Normalize(item.Name.Es) is "BALANZA")
        {
            Output(Localizer.Msg("WeighSelf"));
            return;
        }

        Output(Localizer.Msg("YouWeigh") + item.Weight.ToString(CultureInfo.InvariantCulture)
            + (item.Weight is 1 ? Localizer.Msg("BagUnit") : Localizer.Msg("BagUnits")));
    }

    public void Inventory()
    {
        if (Dead)
        {
            return;
        }

        if (Bag.IsEmpty)
        {
            Output(Localizer.Msg("BagEmpty"));
            return;
        }

        Output(Localizer.Msg("BagContains"));
        Bag.Describe();
    }

    private static string Quoted(string s)
    {
        return $"\"{s}\"";
    }
}
