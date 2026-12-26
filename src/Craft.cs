using UnityEngine;
namespace Goliath {
 /// What the game shows and stores about the aircraft.
 sealed class Craft {
  public string Key,Code,Name,Text;public int Hash;public float Price,Empty;public AircraftDefinition Definition;
  public static readonly Craft Lift=new Craft{Key="VL62",Code="VL-62",Name="VL-62 Goliath",Hash=0x56623201,Price=20,Empty=31000,
   Text="Built as a heavy-lift successor to the Tarantula, the VL-62 pairs a coaxial rotor with two pusher fans and carries armored vehicles of up to 40 tons. Ten wing pylons let it fight its way into a landing zone."};
  public static readonly Craft[] All={Lift};
  public static Craft Of(Unit u){if(u){object d=u.definition;foreach(var c in All)if(!(c.Definition is null)&&ReferenceEquals(d,c.Definition))return c;}return null;}
  public string Pic(string n)=>n;
  public string List(string n)=>System.IO.Path.Combine(Files.Folder,n+".txt");
 }
}
