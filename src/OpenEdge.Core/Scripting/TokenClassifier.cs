using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace OpenEdge.Core.Scripting
{
    public static partial class TokenClassifier
    {
        private static HashSet<string> Set(string names) => new(names.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries), StringComparer.Ordinal);

        private static readonly HashSet<string> GuardNames = Set("""
        ISFLAG ISFLAGT ISNOFLAG ISNOFLAGT CHANCE ISVAR BIGGERTHAN
        ISSETTING ISNOSETTING ISSETTINGASKED ISNOSETTINGASKED ISSETTINGDECLINED ISNOSETTINGDECLINED
        SETTINGVALUEATLEAST SETTINGTEXTSET SETTINGTEXTEMPTY
        ANALSTAGE ANALPREFERENCE ISOUTSIDERULEACTIVE ISNOOUTSIDERULEACTIVE
        ISCONTEXT SETTAGGEDMEDIA IMGTAG VIDTAG
        """);

        private static readonly HashSet<string> BareGuards = Set("""
        ISANALFIRSTDONE ISNOANALFIRSTDONE ISANALTRAININGDECLINED ISANALTRAINING
        ISPETPLAYADVANCEDDECLINED ISNOPETPLAYADVANCEDDECLINED ISPETPLAYADVANCED ISNOPETPLAYADVANCED ISLOBRUNTIMEON
        """);

        private static readonly HashSet<string> BareCommands = Set("""
        ENDSESSION REPEAT EMPTY KNEEL KNEELNO FOURS FOURSNO COLLAR COLLARNO GAG GAGNO
        CLAMP CLAMPNO PLUGASS PLUGASSNO ONA ONANO BINDBALLS BINDBALLSNO CENSORON
        """);

        private static readonly HashSet<string> Commands = Set("""
        START END EXTENDS ASK COMMAND SINGLE TEMPTAG TAG SETCONTEXTMEDIA GOTO FLAG DELFLAG FLAGT DELFLAGT
        INCREMENT DECREMENT SETVAR ADDVAR GETVAR GETTIME LENGTH TEXTFIELD TRIBUTE TASK
        SESSIONTIME SESSIONTIMERELATIVE SHOWFAVOR HIDEFAVOR MOOD SNAP SNAPDOUBLE EXTRAASK LOB LOBNO
        DELIMG LOCKIMG UNLOCKIMG DELVIDEO LOCKVIDEO UNLOCKVIDEO TIME HOOKHANDLED OUTCOME RUNHOOK RUNSCRIPT
        ASMRON ASMROFF DRONINGON DRONINGOFF HYPNOSIS HYPNOSISIMAGESON HYPNOSISIMAGESOFF HYPNOSISPLUS HYPNOSISMIN
        HYPNOSISON HYPNOSISOFF SUBLIMINALAUDIOON SUBLIMINALAUDIOOFF SUBLIMINALON SUBLIMINALOFF STROBEON STROBEOFF
        ILLEGALCUM BREATHPLAY CANCELBREATH ORGASMDENIED SPEED SPEEDUP SPEEDDOWN
        STROKESLOW STROKEON STROKEOFF STROKENORMAL STROKEFAST EDGE EDGEHOLD ORGASMDECIDE
        CBTSTART CBTEXTREMESTART ANALSTART ANALEXTREMESTART SILENTSTOP STOPSTROKING ACTIVATETAGGER
        CUM RUIN DENY CUMSCRIPT RUINSCRIPT DENYSCRIPT PUNISHMENT MAKENOTE
        CBTBALLS CBTCOCK CBTEXTREME CBTPALMING ASSSPANKING NIPPLEPINCHING ANAL VIBE
        CHASTITYON CHASTITYOFF LOSTKEY ANALEXTREME COMMANDMENTS REPORT
        SETSETTING SETSETTINGVALUE SETANALSTAGE SETANALPREFERENCE SETANALTRAINING SETPETPERSONA
        SETOUTSIDERULE SETLOBWINDOW SETCUCKSTAGE SETCUCKFRIDAY SETCHASTITYSTATE SETCENSORINTENSITY SETBREATHTIME
        """);

        [GeneratedRegex(@"^([A-Z][A-Z0-9]*):(.*)$")] private static partial Regex CmdRx();
        [GeneratedRegex(@"^([HDV])([<>=])(-?\d+(?:\.\d+)?):(\S+)$")] private static partial Regex CmpRx();

        public static Token Classify(string raw, bool inHeader)
        {
            if (raw[0] == '@')
            {
                var name = raw[1..].TrimEnd(',', '.', '?', '!', '*', '"');
                if (name.EndsWith("'s", StringComparison.Ordinal)) name = name[..^2];
                return new Token(TokenKind.Vocab, name, raw, raw);
            }

            if (inHeader && CmpRx().Match(raw) is { Success: true } cmp)
                return new Token(TokenKind.Guard, cmp.Groups[1].Value,
                    cmp.Groups[2].Value + cmp.Groups[3].Value + ":" + cmp.Groups[4].Value, raw);

            if (BareGuards.Contains(raw)) return new Token(TokenKind.Guard, raw, "", raw);

            if (CmdRx().Match(raw) is { Success: true } m)
            {
                var name = m.Groups[1].Value;
                var arg = m.Groups[2].Value;
                if (inHeader && name is "TAG" or "SETCONTEXTMEDIA") return new Token(TokenKind.Guard, name, arg, raw);
                if (GuardNames.Contains(name)) return new Token(TokenKind.Guard, name, arg, raw);
                if (Commands.Contains(name) || BareCommands.Contains(name)) return new Token(TokenKind.Command, name, arg, raw);
                return new Token(TokenKind.Unknown, name, arg, raw);
            }

            if (BareCommands.Contains(raw)) return new Token(TokenKind.Command, raw, "", raw);
            return new Token(TokenKind.Word, raw, "", raw);
        }
    }
}
