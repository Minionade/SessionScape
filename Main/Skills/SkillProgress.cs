namespace SessionScape.Main.Skills {
public class SkillProgress { public double Experience {get;set;} public int Level=>SkillExperience.GetLevel(Experience); }
public static class SkillExperience {
 public const int MaximumLevel=99;
 public static int GetExperienceForLevel(int level){if(level<=1)return 0;level=System.Math.Min(level,MaximumLevel);int points=0;for(int i=1;i<level;i++)points+=(int)System.Math.Floor(i+300d*System.Math.Pow(2d,i/7d));return (int)System.Math.Floor(points/4d);}
 public static int GetLevel(double xp){int result=1;for(int i=2;i<=MaximumLevel;i++){if(xp<GetExperienceForLevel(i))break;result=i;}return result;}
}}
