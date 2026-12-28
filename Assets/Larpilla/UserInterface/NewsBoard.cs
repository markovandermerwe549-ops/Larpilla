using UnityEngine;

namespace Larpilla.UI
{
    /// <summary>What has been added, newest first, and how the place works. It only ever tells about things that are in the game.</summary>
    public sealed class NewsBoard : MonoBehaviour
    {
        public static readonly (string title, string text)[] Pages =
        {
            ("NEW IN 0.16", "PETS THAT WALK WITH YOU. YOUR FROG IS ALREADY WAITING. WHEN YOU CLIMB, IT HOLDS ON TO YOUR BACK.\n\nSTROKE IT, PICK IT UP, FEED IT A FISH. CLAP YOUR HANDS AND IT DOES A TRICK. THE MORE IT LIKES YOU, THE MORE COATS IT HAS.\n\nFOURTEEN KINDS IN PET PALS, ON THE PLAZA. GIVE THEM NAMES, AND YOUR HATS."),
            ("NEW IN 0.15", "THE LARPCADE, LEFT OF THE GATE YOU CAME IN BY. SEVEN KINDS OF MACHINES, NO COINS NEEDED: HOOPS, CRABS, A TEST FOR YOUR ARMS, BRICKS, AN EEL, DRUMS, AND A CLAW THAT DOES NOT CHEAT.\n\nTHE BOARD KNOWS THE BEST IN THE ROOM. THE CLAW HAS TWELVE KINDS OF TOYS.\n\nON THE ROOF: DRUMS, A XYLOPHONE, A PIANO AND A GONG. EVERYBODY HEARS YOU PLAY."),
            ("NEW IN 0.14", "THE TRAINING YARD, BESIDE THE GATE YOU CAME IN BY. EIGHT MOVES, EIGHT BELLS, AND A COACH WHO SHOWS YOU HOW.\n\nTIMED RUNS. FOUR OF THEM, THE LAST ONE OVER ALL THE ROOFS. MEDALS, THE GHOST OF YOUR BEST RUN, AND A BOARD FOR EVERYBODY IN THE ROOM.\n\nEVERY GROUND FEELS DIFFERENT IN YOUR HANDS. THREE COSTUMES ARE ONLY FOR THOSE WHO EARN THEM HERE."),
            ("NEW IN 0.13", "THE PLAZA. A SQUARE WITH A FOUNTAIN, THE GAME MODE HALL AND FOUR SHOPS. EVERY ROOF CAN BE CLIMBED. UP THE STAIRS, YOUR FISH SWIM IN TWO AQUARIUMS.\n\n215 NEW COSTUMES. HATS, WINGS, PETS FOR YOUR SHOULDER, SUITS, THINGS TO HOLD. BUY THEM WITH LARPBUX, KEEP UP TO SIX OUTFITS, AND LOOK FOR WHAT IS CHEAPER TODAY.\n\nTHE SPAWN ROOM HAS BEEN DONE UP."),
            ("NEW IN 0.12", "FISHING. A LAKE WITH DAY, NIGHT AND RAIN, 123 KINDS OF FISH, A TACKLE SHOP, A MARKET AND A FISH BOOK.\n\nLARPBUX. EARN THEM WITH FISH, QUESTS, COINS AND GAMES IN THE GRID. THEY CANNOT BE BOUGHT.\n\nLEVELS, QUESTS FOR EVERY DAY AND EVERY WEEK, AND MORE THAN 500 ACHIEVEMENTS."),
            ("HOUSE RULES", "BE KIND. NO INSULTS, NO THREATS, NOTHING ABOUT WHERE SOMEBODY COMES FROM OR WHAT THEY LOOK LIKE.\n\nDO NOT TELL ANYBODY YOUR REAL NAME, ADDRESS OR SCHOOL.\n\nIF SOMEBODY SPOILS IT, MUTE OR BLOCK THEM ON THE BOARD THAT SHOWS WHO IS HERE."),
            ("GOOD TO KNOW", "THIS IS A VERY EARLY BETA. THINGS WILL BREAK. TELL US ON DISCORD.\n\nYOUR LARPBUX, FISH AND COSTUMES LIVE ON YOUR HEADSET. IF YOU DELETE THE GAME, THEY ARE GONE.\n\nEVERYBODY NEEDS THE SAME VERSION TO MEET."),
        };
        public Vector2 size = new Vector2(3.4f, 1.9f); int page; LarpText heading, body, count; public int Page => page; public UiKit.Button Next { get; private set; } public UiKit.Button Back { get; private set; }

        void Start()
        {
            float w = size.x, h = size.y; UiKit.AddSlab(transform, new Vector3(0f, 0f, -0.02f), new Vector3(w, h, 0.03f), Palette.Ink, 0.5f); LarpText.Create(transform, "LARPILLA NEWS", new Vector3(-w * 0.5f + 0.09f, h * 0.5f - 0.12f, 0.002f), 0.105f, Palette.Teal, Align.Left, Face.Title); count = LarpText.Create(transform, "", new Vector3(w * 0.5f - 0.09f, h * 0.5f - 0.12f, 0.002f), 0.060f, Palette.Hazard, Align.Right);
            heading = LarpText.Create(transform, "", new Vector3(0f, h * 0.5f - 0.30f, 0.002f), 0.150f, Palette.Bone, Align.Centre, Face.Title, w * 0.9f); body = LarpText.Create(transform, "", new Vector3(0f, 0.04f, 0.002f), 0.068f, Palette.Bone, Align.Centre, Face.Body, w * 0.93f);
            Back = UiKit.AddButton(transform, "<", new Vector3(-0.32f, -h * 0.5f + 0.17f, 0f), new Vector2(0.52f, 0.20f), Palette.Steel, () => Turn(-1), 0.10f); Next = UiKit.AddButton(transform, ">", new Vector3(0.32f, -h * 0.5f + 0.17f, 0f), new Vector2(0.52f, 0.20f), Palette.Teal, () => Turn(1), 0.10f); Turn(0);
        }
        void Turn(int by) { page = (page + by + Pages.Length) % Pages.Length; heading.Text = Pages[page].title; body.Text = Pages[page].text; count.Text = $"{page + 1} OF {Pages.Length}"; }
    }
}
