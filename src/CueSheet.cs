using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Globalization;
static class CueSheet {
    const string Note="♫";
    static readonly Regex Tag=new Regex(@"\[(\d{1,3}):(\d{1,2})(?:[.:](\d{1,6}))?\]");
    static readonly Regex Break=new Regex(@"(?i)^(?:[♫♪🎵🎶\s]*|\[?(instrumental|intro|outro|музыка|проигрыш|инструментал|интро)\]?)$");
    internal static List<Tuple<double,string>> Timed(string raw,double duration){
        var entries=new List<Tuple<double,string>>();
        if(String.IsNullOrWhiteSpace(raw))return entries;
        var off=Regex.Match(raw,@"(?i)\[offset:\s*([+-]?\d{1,7})\s*\]");
        double shift=off.Success?int.Parse(off.Groups[1].Value)/1000.0:0;
        foreach(string line in raw.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)){
            var tags=Tag.Matches(line);
            if(tags.Count==0)continue;
            var content=Regex.Replace(Tag.Replace(line,""),@"<\d{1,3}:\d{2}(?:[.:]\d+)?>","").Trim();
            if(Break.IsMatch(content))content=Note;
            foreach(Match m in tags){
                double t=int.Parse(m.Groups[1].Value)*60+int.Parse(m.Groups[2].Value)-shift;
                if(m.Groups[3].Success)t+=double.Parse("0."+m.Groups[3].Value,CultureInfo.InvariantCulture);
                entries.Add(Tuple.Create(Math.Max(0,t),content));
            }
        }
        var rows=entries.GroupBy(x=>x.Item1).OrderBy(x=>x.Key).Select(g=>g.FirstOrDefault(x=>x.Item2!=Note)??g.First()).ToList();
        if(!rows.Any(x=>x.Item2!=Note))return new List<Tuple<double,string>>();
        return Rests(rows,duration);
    }
    internal static List<Tuple<double,string>> Rests(List<Tuple<double,string>> rows,double duration){
        var cues=new List<Tuple<double,string>>();
        for(int i=0;i<rows.Count;i++){
            var row=rows[i];
            if(row.Item2==Note && cues.Count>0 && cues.Last().Item2==Note)continue;
            cues.Add(row);
            if(row.Item2==Note || i+1<rows.Count && rows[i+1].Item2==Note)continue;
            double gap=(i+1<rows.Count?rows[i+1].Item1:duration)-row.Item1;
            if(gap>=14)cues.Add(Tuple.Create(row.Item1+Math.Min(10,Math.Max(6,2+row.Item2.Length*.14)),Note));
        }
        return cues;
    }
    internal static List<Tuple<double,string>> Untimed(string plain,double duration,double onset){
        var result=new List<Tuple<double,string>>();
        if(String.IsNullOrWhiteSpace(plain)||duration<=0)return result;
        var words=plain.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).Select(x=>x.Trim())
            .Where(x=>x.Length>0 && !Regex.IsMatch(x,@"(?i)^(\[.*?\]|Paroles de la chanson .+ par .+|[♫♪]+)$")).ToArray();
        var weights=words.Select(x=>Math.Sqrt(Math.Max(9,Math.Min(65,x.Length)))).ToArray();
        double total=weights.Sum(),elapsed=0,span=Math.Max(.1,duration-onset-Math.Min(5,duration*.035));
        for(int i=0;i<words.Length;i++){
            result.Add(Tuple.Create(onset+span*elapsed/total,words[i]));
            elapsed+=weights[i];
        }
        return result;
    }
}
