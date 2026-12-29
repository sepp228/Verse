using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

// C# 5 / .NET Framework. Only the requested title and artist go to LRCLIB.
static class LyricsSearch
{
    const string Noise = @"(?:official(?:\s+(?:music|lyric|audio|video))*(?:\s+video)?|music\s+video|lyrics?(?:\s+video)?|visuali[sz]er|audio|video|mv|hd|hq|[48]k|текст(?:\s+песни)?|аудио|видео|клип|премьера|официальн\w*|オリジナル曲|v[2-6])";
    const string Mix = @"(?i)\b(remix|remixed|live|acoustic|slowed|sped\s*up|nightcore|cover|караоке|instrumental|кавер|ремикс|акустика)\b";
    const string Feat = @"(?i)\s*(?:[\(\[]?\s*\b(?:feat(?:uring)?|ft|при\s+участии)\.?\s+).*$";
    static string Clean(string value)
    {
        string s = WebUtility.HtmlDecode((value ?? "").Trim()).Normalize(NormalizationForm.FormKC);
        s = Regex.Replace(s, @"[\u200B-\u200F\uFEFF]", "");
        s = Regex.Replace(s, @"\s+", " ");
        s = Regex.Replace(s, @"(?i)[\[【(]\s*"+Noise+@"(?!\p{L})[^\]】)]*[\]】)]", " ");
        s = Regex.Replace(s, @"(?i)^[【\[](?:初音ミク|鏡音リン|鏡音レン|重音テト|巡音ルカ|vocaloid)[】\]]", "");
        s = Regex.Replace(s, @"(?i)(?:\s*[\-|–—:]\s*|\s+)"+Noise+@"\s*$", "");
        s = Regex.Replace(s, @"(?i)\s*(?:-\s*Topic|\s*VEVO|\s+official(?:\s+channel)?|\s+официальный канал)$", "");
        return Regex.Replace(s, @"\s+", " ").Trim(' ', '|', '–', '—', '-', '«', '»', '"', '“', '”', '「', '」');
    }
    static string Core(string s)
    {
        s = Regex.Replace(s, Feat, "");
        s = Regex.Replace(s, @"(?i)\s*(?:\(|\[|[-–—]\s*)?(?:\d{4}\s+)?remaster(?:ed)?(?:\s+\d{4})?[\])]?$", "");
        // Also retain the unstripped version as a search option.
        s = Regex.Replace(s, @"(?i)\s*[\[(][^\[\]()]*" + Mix + @"[^\[\]()]*[\])]\s*$", "");
        return s.Trim();
    }
    static string MainArtist(string s)
    {
        return Regex.Split(Regex.Replace(s, Feat, ""), @"(?i)\s+(?:x|&|и|vs\.?)\s+|[,;]\s+")[0].Trim();
    }
    static string Plain(string s)
    {
        s = s.ToLowerInvariant().Replace('ё','е').Normalize(NormalizationForm.FormD);
        s = Regex.Replace(s, @"(?<=[A-Za-z])\p{Mn}+", "").Normalize(NormalizationForm.FormC);
        return Regex.Replace(s, @"[^\p{L}\p{N}]+", " ").Trim();
    }
    static readonly string[] Latin = {"a","b","v","g","d","e","zh","z","i","y","k","l","m","n","o","p","r","s","t","u","f","kh","ts","ch","sh","shch","","y","","e","yu","ya"};
    static string Roman(string s)
    {
        var b = new StringBuilder();
        foreach(char c in s.ToLowerInvariant().Replace('ё','е'))
            if(c>='а' && c<='я') b.Append(Latin[c-'а']); else b.Append(c);
        return b.ToString();
    }
    static string Key(string s)
    {
        return Plain(Roman(FixLetters(s))).Replace(" ", "");
    }
    static string FixLetters(string s)
    {
        // Cyrillic → Latin for English-indexed releases, or fix a single Latin
        // look-alike in an otherwise Cyrillic word, as in "Cерега".
        return Regex.Replace(s, @"(?i)(?<=\p{IsCyrillic})[aceopxykmtbh]|[aceopxykmtbh](?=\p{IsCyrillic})",
            m => "асеорхукмтвн"["aceopxykmtbh".IndexOf(m.Value.ToLowerInvariant()[0])].ToString());
    }
    static string Alternate(string s)
    {
        var fixedText = FixLetters(s);
        return fixedText == s ? Roman(s) : fixedText;
    }
    static string[] MixKinds(string s)
    {
        return Regex.Matches(s, Mix).Cast<Match>().Select(m=>m.Value.ToLowerInvariant().Replace("ремикс","remix").Replace("кавер","cover").Replace(" ","")).Distinct().ToArray();
    }
    sealed class Target
    {
        public string Title, Artist, Whole, Channel;
        public double Length;
        public bool Split;
        public Target(string rawTitle, string rawArtist, string n, string a, double d)
        {
            Whole = Clean(rawTitle); Channel = Clean(rawArtist);
            Title = Clean(n); Artist = Clean(a); Length=d;
            if(Title.Length==0)Title=Whole;
            if(Artist.Length==0)Artist=Channel;
            var pieces = Regex.Split(Whole, @"\s+[-–—|/:]\s+|[–—|]|\s*:\s+");
            if(pieces.Length==1 && Whole.IndexOf('-')>0 && Whole.Count(c=>c=='-')==1 && (Title==Whole || Artist==Channel))
            {
                var sides=Whole.Split('-');
                if(Key(sides[0])==Key(Channel) || Key(sides[1])==Key(Channel))pieces=sides;
            }
            if(pieces.Length==2 && pieces.All(x=>Clean(x).Length>0))
            {
                var left=Clean(pieces[0]); var right=Clean(pieces[1]);
                if(Key(right)==Key(Channel) || Key(left)==Key(Title) && Key(right)==Key(Artist)){
                    Title=left;Artist=right;
                }else if(Key(Whole)==Key(Title) || Key(right)==Key(Title) || Key(left)==Key(Artist)){
                    Title=right;Artist=left;
                }
                Split=true;
            }
            if(Artist.Length>=3 && Title.StartsWith(Artist+" ",StringComparison.OrdinalIgnoreCase)){
                Title=Clean(Title.Substring(Artist.Length)); Split=true;
            }
        }
        public IEnumerable<string> Queries()
        {
            string t=Core(Title),a=MainArtist(Artist);
            if(t.Length==0)t=Title;
            yield return t+" "+a;
            if(t!=Title)yield return Title+" "+a;
            yield return t;
            string simplified=Plain(t+" "+a);
            if(simplified!=(t+" "+a).ToLowerInvariant())yield return simplified;
            if(Split && !String.Equals(Artist,Channel,StringComparison.OrdinalIgnoreCase) && (Key(t)==Key(Channel) || t.Length>14))yield return a;
            yield return Alternate(t+" "+a);
            if(t!=Title)yield return Title;
            if(Regex.IsMatch(t,@"[ёЁ]"))yield return t.Replace('ё','е').Replace('Ё','Е');
            if(!Split && t.Contains(" ")){
                var words=t.Split(' ');
                yield return string.Join(" ",words.Skip(1));
            }
        }
    }

    static bool Timed(Verse.Song s)
    {
        return !String.IsNullOrWhiteSpace(s.syncedLyrics) &&
            Regex.IsMatch(s.syncedLyrics,@"(?m)\[\d{1,3}:\d\d(?:[.:]\d+)?\][^\r\n]*[\p{L}\p{N}]");
    }
    static double Score(Target t, Verse.Song s)
    {
        if(s==null || String.IsNullOrWhiteSpace(s.trackName) || s.trackName.Length>512 ||
           (s.artistName??"").Length>512 || (!Timed(s) && String.IsNullOrWhiteSpace(s.plainLyrics)))return -1;
        string title=Clean(s.trackName), artist=Clean(s.artistName);
        string wantedTitle=Key(Core(t.Title)), candidateTitle=Key(Core(title));
        string wantedArtist=Key(MainArtist(t.Artist)), candidateArtist=Key(MainArtist(artist));
        if(wantedTitle=="" || candidateTitle=="")return -1;
        bool artistMatch=candidateArtist!="" && (candidateArtist==wantedArtist || Key(artist)==Key(t.Artist) ||
            (wantedArtist.Length>=4 && Regex.Split(artist,@"(?i)\s+(?:x|&|и|vs\.?|feat\.?|ft\.?)\s+|[,;]\s+").Any(x=>Key(x)==wantedArtist)));
        bool same=wantedTitle==candidateTitle || Key(t.Title)==Key(title);
        bool combined=candidateArtist.Length>=2 && (Key(t.Whole)==candidateArtist+candidateTitle || Key(t.Whole)==candidateTitle+candidateArtist);
        bool reversed=t.Split && wantedTitle==candidateArtist && wantedArtist==candidateTitle;
        if(!same && !combined && !reversed)return -1;
        bool known=t.Length>0 && s.duration>0;
        double diff=known?Math.Abs(t.Length-s.duration):0;
        if(known && (t.Length<s.duration*.65 || t.Length>s.duration*1.55 || diff>90))return -1;
        var source=MixKinds(t.Whole); var candidate=MixKinds(s.trackName);
        if(candidate.Except(source).Any())return -1;
        if(source.Except(candidate).Any() && (!known || diff>3 || !artistMatch))return -1;
        if(!artistMatch && !combined && !reversed){
            // A loose uploader name is not enough evidence for a common title.
            if(!known || diff>2 || t.Split || wantedTitle.Length<8 || candidateTitle!=wantedTitle)return -1;
        }
        bool timed=Timed(s);

        double score=100;
        if(artistMatch || combined || reversed)score+=38;
        if(Key(title)==Key(t.Title))score+=4;
        if(Plain(artist)==Plain(t.Artist))score+=4;
        if(timed)score+=35;
        if(source.SequenceEqual(candidate))score+=4;
        if(known)score+=10-Math.Min(31,diff);
        if(timed && known){
            // Disfavor LRC data that runs past its own sound recording.
            var tags=Regex.Matches(s.syncedLyrics,@"\[(\d{1,3}):(\d\d)(?:[.:]\d+)?\]");
            if(tags.Count>0){
                var last=tags[tags.Count-1];
                double end=int.Parse(last.Groups[1].Value)*60+int.Parse(last.Groups[2].Value);
                if(end>s.duration+5)score-=22;
                if(tags.Count<=2 && s.duration>45)score-=20;
            }
        }
        return score;
    }
    public static async Task<Verse.Song> Find(string rawTitle,string rawArtist,string n,string a,double duration,Func<bool> current)
    {
        var t=new Target(rawTitle,rawArtist,n,a,duration);
        if(t.Title.Length==0 || t.Title.Length>384 || t.Artist.Length>256)return null;
        Verse.Song best=null;
        double bestScore=-1;
        var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var watch=System.Diagnostics.Stopwatch.StartNew();
        foreach(var raw in t.Queries()){
            if(!current())return null;
            if(seen.Count>=5 || watch.ElapsedMilliseconds>10500)break;
            string q=Regex.Replace(raw,@"\s+"," ").Trim();
            if(q.Length==0 || q.Length>512 || !seen.Add(q))continue;
            try{
                using(var client=new WebClient()){
                    client.Encoding=Encoding.UTF8;
                    client.Headers["User-Agent"]="VerseDesktop/1.2";
                    Task<string> operation=client.DownloadStringTaskAsync("https://lrclib.net/api/search?q="+Uri.EscapeDataString(q));
                    int remaining=(int)Math.Max(1,Math.Min(4300,10500-watch.ElapsedMilliseconds));
                    if(await Task.WhenAny(operation,Task.Delay(remaining))!=operation){
                        client.CancelAsync();if(best==null)throw new WebException("timeout");break;
                    }
                    string json=await operation;
                    if(!current())return null;
                    if(String.IsNullOrWhiteSpace(json) || json.Length>6000000)continue;
                    var songs=new JavaScriptSerializer{MaxJsonLength=6000000}.Deserialize<Verse.Song[]>(json);
                    if(songs==null)continue;
                    foreach(var song in songs){
                        double score=Score(t,song);
                        if(score>bestScore){bestScore=score;best=song;}
                    }
                    if(bestScore>=1000 || (bestScore>=175 && Timed(best) && Math.Abs(duration-best.duration)<2.5))break;
                }
            }catch(WebException e){
                var response=e.Response as HttpWebResponse;
                if(response==null){if(best==null)throw;break;}
                int code=(int)response.StatusCode;response.Close();
                if(code==429 || code>=500){if(best==null)throw;break;}
            }catch(ArgumentException){}catch(InvalidOperationException){}
        }
        return current()?best:null;
    }
}
