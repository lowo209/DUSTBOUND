using UnityEngine;
using UnityEngine.InputSystem;
using static Dustbound.Ink;
using static Dustbound.Print;
using static UnityEngine.Mathf;

namespace Dustbound
{
    public sealed partial class RallyUI
    {
        enum Field
        {
            None,
            Name,
            Address,
            Code,
        }

        Field editing;
        string draft = "";
        bool overwrite;
        Keyboard entryKeyboard;

        void BeginEdit(Field what)
        {
            EndEdit(false);
            editing = what;
            draft = what switch
            {
                Field.Name => g.room.Name,
                Field.Address => g.room.Address,
                _ => g.room.Code,
            };
            overwrite = true;
            entryKeyboard = Keyboard.current;
            if (entryKeyboard != null)
                entryKeyboard.onTextInput += EnterCharacter;
        }

        void EnterCharacter(char ch)
        {
            if (editing == Field.None || char.IsControl(ch))
                return;
            bool valid = ch >= '0' && ch <= '9';
            if (editing == Field.Name)
                valid |= ch == '-' || ch >= 'a' && ch <= 'z' || ch >= 'A' && ch <= 'Z';
            if (editing == Field.Address)
                valid |= ch == '.';
            if (!valid)
                return;
            if (overwrite)
                draft = "";
            overwrite = false;
            int width =
                editing == Field.Name ? DriverCard.Limit
                : editing == Field.Address ? 15
                : 6;
            if (draft.Length < width)
                draft += char.ToUpperInvariant(ch);
        }

        public void EndEdit(bool save)
        {
            if (entryKeyboard != null)
                entryKeyboard.onTextInput -= EnterCharacter;
            entryKeyboard = null;
            if (save)
            {
                var room = g.room;
                if (editing == Field.Name)
                    room.Identify(draft);
                else if (editing == Field.Address)
                    room.Edit(draft, room.Code);
                else if (editing == Field.Code)
                    room.Edit(room.Address, draft);
            }
            editing = Field.None;
        }

        void PasteRoom()
        {
            EndEdit(false);
            if (g.room.InviteFrom(GUIUtility.systemCopyBuffer))
            {
                Move(5);
                g.Say("Invitation ready. Select Join race");
            }
            else
                g.Say("Copy an invitation from the host first");
        }

        bool EntryInput()
        {
            if (g.page != Page.Multiplayer || g.room.Active)
                return false;
            if (Controls.Held(Key.LeftCtrl) || Controls.Held(Key.RightCtrl))
            {
                if (Controls.Press(Key.V))
                {
                    var s = GUIUtility.systemCopyBuffer ?? "";
                    if (editing == Field.None || s.Contains("#"))
                        PasteRoom();
                    else if (s.Length <= 32)
                    {
                        overwrite = true;
                        foreach (var ch in s.Trim())
                            EnterCharacter(ch);
                    }
                }
                return true;
            }
            if (editing == Field.None)
                return false;
            if (Controls.Back)
            {
                EndEdit(false);
                return true;
            }
            if (Controls.Accept || Controls.Press(Key.Tab))
            {
                var field = editing;
                EndEdit(true);
                if (field == Field.Address)
                {
                    Move(4);
                    BeginEdit(Field.Code);
                }
                else if (field == Field.Code)
                    Move(5);
                return true;
            }
            if (Controls.Press(Key.Backspace))
            {
                if (overwrite)
                    draft = "";
                else if (draft.Length > 0)
                    draft = draft.Substring(0, draft.Length - 1);
                overwrite = false;
            }
            if (Controls.Mouse != null && Controls.Mouse.leftButton.wasPressedThisFrame)
            {
                EndEdit(true);
                return false;
            }
            return true;
        }

        void RoomAction(int id, int dx)
        {
            var n = g.room;
            if (n.Waiting)
            {
                g.Back();
                return;
            }
            if (!n.Active)
            {
                switch (id)
                {
                    case 0:
                        n.Open(true);
                        break;
                    case 1:
                        BeginEdit(Field.Name);
                        break;
                    case 2:
                        PasteRoom();
                        break;
                    case 3:
                        BeginEdit(Field.Address);
                        break;
                    case 4:
                        BeginEdit(Field.Code);
                        break;
                    case 5:
                        n.Open(false);
                        break;
                    case 6:
                        ChangeVehicle(dx);
                        break;
                }
                return;
            }
            if (!n.Joined || n.Grid.state != RoundState.Open)
                return;
            switch (id)
            {
                case 0:
                    if (n.Host)
                        n.StartRound();
                    else
                        n.Choose(!n.Grid[n.Slot].Ready);
                    break;
                case 1:
                    ChangeVehicle(dx);
                    n.Choose(false);
                    break;
                case 2 when n.Host:
                    n.Change((RaceMode)Loop((int)n.Grid.mode + dx, 3), n.Grid.light);
                    break;
                case 3 when n.Host:
                    n.Change(n.Grid.mode, (Sun)Loop((int)n.Grid.light + dx, 3));
                    break;
                case 4 when n.Host && n.MultipleAddresses:
                    n.CycleAddress(dx);
                    break;
                case 4 when n.Host:
                case 5 when n.Host && n.MultipleAddresses:
                    if (string.IsNullOrEmpty(n.Local))
                    {
                        g.Say("Share your IPv4 address and code");
                        break;
                    }
                    GUIUtility.systemCopyBuffer = n.Invite;
                    g.Say("Invitation copied");
                    break;
                default:
                    g.Back();
                    break;
            }
        }

        string Value(Field field, string value, string hint)
        {
            if (editing == field)
                return draft + (Time.unscaledTime % 1 < .6f ? "_" : " ");
            return value.Length == 0 ? hint : value;
        }

        void PrivateMenu()
        {
            var n = g.room;
            if (n.Waiting)
            {
                Title("CONNECTING");
                Label("Looking for the host", L, 301, 31, paper, 3);
                Label(n.Address, L, 366, 33, amber);
                Action("CANCEL", 467);
                RouteCard();
                return;
            }
            if (!n.Joined)
            {
                Title("MULTIPLAYER");
                Action("HOST PRIVATE RACE", 238, -1, rowWidth - 16, 70);
                Row("Driver name", Value(Field.Name, n.Name, "Enter name"), 321, false);
                Label("JOIN A FRIEND", L + 5, 446, 26, amber);
                Action("PASTE INVITE", 481, -1, rowWidth - 16, 63);
                Row("Host address", Value(Field.Address, n.Address, "IPv4"), 559, false);
                Row("Room code", Value(Field.Code, n.Code, "6 digits"), 632, false);
                Action("JOIN RACE", 706, -1, rowWidth - 16, 65);
                Row("Vehicle", g.machine.name, 871);
                Label(
                    editing == Field.None ? n.Message : "Enter to save    /    Esc to cancel",
                    L + 4,
                    814,
                    24,
                    amber,
                    3
                );
                RouteCard();
                JoinTips();
                return;
            }
            RoomGrid(n);
        }

        void JoinTips()
        {
            float width = Min(818, W - L * 2 - 683);
            float left = W - L - width;
            float y = H - 575;
            art.Rect(left, y, width, 181, A(night, .84f), 20);
            ink.Icon(10, left + 43, y + 42, 1.05f, mint);
            Label("2 TO 4 DRIVERS    /    DIRECT CONNECTION", left + 77, y + 43, 23, mint);
            Label("Share an invite on a LAN or private network.", left + 32, y + 90, 26, paper, 3);
            Label("Use a reachable IPv4 address and UDP 29467.", left + 32, y + 134, 23, steel, 3);
        }

        void RoomGrid(RaceRoom n)
        {
            var grid = n.Grid;
            var me = grid[n.Slot];
            bool host = n.Host;
            Title("PRIVATE RACE");
            string button = host
                ? grid.CanLaunch
                    ? "START RACE"
                    : "WAITING FOR DRIVERS"
                : me.Ready
                    ? "CANCEL READY"
                    : "READY UP";
            Action(button, 244, -1, rowWidth - 16, 73);
            Row("Vehicle", g.machine.name, 342);
            if (host)
            {
                Row("Race mode", Formats[(int)grid.mode], 415);
                Row("Light", Times[(int)grid.light], 488);
                if (n.MultipleAddresses)
                    Row("Invite address", n.Local, 561);
                Action("COPY INVITE", n.MultipleAddresses ? 637 : 582, -1, rowWidth - 16, 65);
                Action("CLOSE ROOM", n.MultipleAddresses ? 711 : 662, -1, rowWidth - 16, 65);
            }
            else
            {
                Action("LEAVE ROOM", 437, -1, rowWidth - 16, 65);
                Label("HOST SETTINGS", L + 4, 569, 22, steel);
                Label(FormatsLarge[(int)grid.mode], L, 631, 52, paper, 1);
                Label(Times[(int)grid.light] + "    /    " + n.Ping + " ms", L + 4, 697, 25, steel, 3);
            }
            Label("SUMMIT DIVIDE    /    2.7 KM", L + 4, 807, 25, amber);
            Label("Non-contact cars. Shared timing and hazards.", L + 4, 854, 24, paper, 3);
            float width = Min(830, W - L * 2 - 683);
            float x = W - L - width,
                y = H - 666;
            art.Rect(x, y, width, 505, A(night, .93f), 21);
            art.Rect(x + 27, y + 30, 8, 66, vermilion, 9);
            Label("ROOM", x + 60, y + 44, 22, steel);
            Label(n.Code, x + 56, y + 86, 47, amber, 1);
            Label(host ? "HOST ADDRESS" : "CONNECTED TO", W - L - 28, y + 44, 20, steel, 2, 2);
            string ip = host ? n.Local : n.Address;
            Label(ip.Length == 0 ? "Your IPv4" : ip, W - L - 29, y + 88, 29, paper, 0, 2);
            art.Rect(x + 30, y + 134, width - 59, 2, A(steel, .2f));
            Label("DRIVERS    /    " + grid.count + " OF 4", x + 34, y + 174, 22, steel);
            Label("STATUS", W - L - 32, y + 174, 20, steel, 0, 2);
            for (int i = 0; i < Lineup.Capacity; i++)
            {
                var member = grid[i];
                float row = y + 207 + i * 70;
                bool taken = i < grid.count;
                bool here = i == n.Slot;
                art.Rect(x + 23, row, width - 45, 59, A(here ? mint : paper, here ? .14f : .05f), 6);
                Label(Nos[i], x + 40, row + 29, 25, here ? mint : steel, 1);
                if (!taken)
                {
                    Label("Open seat", x + 95, row + 29, 24, A(steel, .61f), 3);
                    continue;
                }
                var card = member.driver;
                if (card.tag != 0)
                {
                    art.Rect(x + 71, row + 13, 7, 33, Hex(Outfit.Colours[card.paint]), 5);
                    Label(g.handling.cars[card.car].name, x + width * .50f, row + 30, 21, steel, 3);
                }
                var name = grid.Display(i);
                Label(name, x + 95, row + 29, name.Length > 8 ? 19 : 22, here ? mint : paper);
                Label(
                    i == 0 ? "HOST"
                        : member.Ready ? "READY"
                        : "IN LOBBY",
                    W - L - 38,
                    row + 30,
                    19,
                    i == 0 ? amber
                        : member.Ready ? mint
                        : steel,
                    2,
                    2
                );
            }
        }
    }
}
