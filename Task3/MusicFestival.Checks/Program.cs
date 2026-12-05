// AI attribution: OpenAI ChatGPT, 18 October 2026. See ../MusicFestival/LEARNING.txt.
// BEGIN AI-GENERATED CODE QUOTATION "
using MusicFestival.Models;

int passed = 0;
int failed = 0;
void Check(string name, Action action)
{
    try { action(); passed++; Console.WriteLine($"PASS {name}"); }
    catch (Exception error) { failed++; Console.WriteLine($"FAIL {name}: {error.Message}"); }
}
void Require(bool condition) { if (!condition) throw new Exception("Assertion failed."); }
void Reject<T>(Action action) where T : Exception
{
    try { action(); }
    catch (T) { return; }
    throw new Exception($"Expected {typeof(T).Name}.");
}
Genre rock = new(1, "Rock");
Genre pop = new(2, "Pop");
Genre electronic = new(3, "Electronic");
ProductCategory food = new(1, "Food");
ProductCategory drinks = new(2, "Drinks");
ProductCategory merch = new(3, "Merchandise");
ProductCategory accessories = new(4, "Accessories");
Performer MakePerformer() => new("Alex", "00101", "alex@example.com", 1500m, new[] { rock, pop }, 101);
Crew MakeCrew(EmploymentType type = EmploymentType.FullTime, int hours = 25) =>
    new("Taylor", "00201", "taylor@example.com", 20m, type, hours, 201);
Vendor MakeVendor() => new("Jordan", "00301", "jordan@example.com", "Kitchen", new[] { food, drinks, merch }, 301);

Check("Person is abstract", () => Require(typeof(Person).IsAbstract));
Check("Derived classes inherit Person", () => Require(new Person[] { MakePerformer(), MakeCrew(), MakeVendor() }.Length == 3));
Check("Identity and role have no setter", () =>
{
    foreach (Type type in new[] { typeof(Person), typeof(Performer), typeof(Crew), typeof(Vendor) })
        foreach (string name in new[] { "PersonId", "Role" })
            Require(type.GetProperty(name)!.SetMethod is null);
});
Check("Getters expose no direct writable fields", () =>
{
    foreach (Type type in new[] { typeof(Performer), typeof(Crew), typeof(Vendor), typeof(Genre), typeof(ProductCategory) })
        foreach (var property in type.GetProperties()) Require(property.SetMethod is null);
});
Check("New candidate ID is zero", () => Require(new Crew("A", "01", "a@b.com", 1m, EmploymentType.PartTime, 1).PersonId == 0));
Check("Negative ID rejected", () => Reject<ArgumentOutOfRangeException>(() => new Crew("A", "01", "a@b.com", 1m, EmploymentType.PartTime, 1, -1)));
Check("Stored ID and leading telephone zero retained", () => Require(MakePerformer().PersonId == 101 && MakePerformer().Telephone == "00101"));
Check("Contact normalization", () => { var p=MakePerformer(); p.UpdateContact(" Alex ", " 00101 ", " Alex@example.com "); Require(p.Name=="Alex" && p.Telephone=="00101" && p.Email=="Alex@example.com"); });
Check("Valid contact update keeps identity and role", () => { var p=MakePerformer(); p.UpdateContact("Other", "009", "other@example.com"); Require(p.Name=="Other" && p.PersonId==101 && p.Role==Role.Performer); });
foreach (string invalid in new[] { "", " ", "\t\n", new string('a',151) })
    Check($"Invalid name length {invalid.Length}", () => Reject<ArgumentException>(() => MakePerformer().UpdateContact(invalid,"01","a@b.com")));
Check("Null name rejected", () => Reject<ArgumentException>(() => MakePerformer().UpdateContact(null!,"01","a@b.com")));
Check("Blank telephone rejected", () => Reject<ArgumentException>(() => MakePerformer().UpdateContact("A"," ","a@b.com")));
Check("Long telephone rejected", () => Reject<ArgumentException>(() => MakePerformer().UpdateContact("A",new string('0',31),"a@b.com")));
foreach (string invalid in new[] { "", " ", "a b@example.com", "a\tb@example.com", new string('a',255) })
    Check($"Invalid email length {invalid.Length}", () => Reject<ArgumentException>(() => MakePerformer().UpdateContact("A","01",invalid)));
Check("Contact update fails without partial mutation", () => { var p=MakePerformer(); Reject<ArgumentException>(()=>p.UpdateContact("Changed","009","bad email")); Require(p.Name=="Alex" && p.Telephone=="00101" && p.Email=="alex@example.com"); });
Check("Exact SQL text capacities accepted", () => { var p=MakePerformer(); p.UpdateContact(new string('a',150),new string('0',30),new string('a',254)); Require(p.Name.Length==150 && p.Email.Length==254); });
Check("Performer details and role", () => Require(MakePerformer().Fee==1500m && MakePerformer().Genres.Count==2 && MakePerformer().Role==Role.Performer));
Check("Performer successful replacement", () => { var p=MakePerformer(); p.UpdateDetails(1800m,new[]{pop,electronic}); Require(p.Fee==1800m && p.Genres[0].GenreId==2); });
foreach (Genre[] invalid in new[] { Array.Empty<Genre>(), new[]{rock}, new[]{rock,pop,electronic}, new[]{rock,new Genre(1,"Same ID")}, new Genre[]{rock,null!} })
    Check($"Invalid genre collection size {invalid.Length}", () => Reject<ArgumentException>(()=>MakePerformer().UpdateDetails(1m,invalid)));
Check("Null genre list rejected",()=>Reject<ArgumentNullException>(()=>MakePerformer().UpdateDetails(1m,null!)));
Check("Performer invalid update is atomic",()=>{ var p=MakePerformer(); Reject<ArgumentException>(()=>p.UpdateDetails(999m,new[]{rock})); Require(p.Fee==1500m && p.Genres.Count==2); });
Check("Input genre list is copied",()=>{ var list=new List<Genre>{rock,pop}; var p=MakePerformer(); p.UpdateDetails(1m,list); list.Clear(); Require(p.Genres.Count==2); });
Check("Genre getter blocks mutation",()=>{ var p=MakePerformer(); Reject<NotSupportedException>(()=>((IList<Genre>)p.Genres).Add(electronic)); Require(p.Genres.Count==2); });
Check("Shared genres allowed for different performers",()=>Require(MakePerformer().Genres[0].GenreId==new Performer("B","02","b@c.com",1m,new[]{rock,pop},102).Genres[0].GenreId));
foreach (var pair in new[] { (EmploymentType.FullTime,25),(EmploymentType.FullTime,40),(EmploymentType.PartTime,1),(EmploymentType.PartTime,24) })
    Check($"Valid hours {pair}",()=>Require(MakeCrew(pair.Item1,pair.Item2).WeeklyHours==pair.Item2));
foreach (var pair in new[] { (EmploymentType.FullTime,24),(EmploymentType.FullTime,41),(EmploymentType.PartTime,0),(EmploymentType.PartTime,25),(EmploymentType.PartTime,-1) })
    Check($"Invalid hours {pair}",()=>Reject<ArgumentOutOfRangeException>(()=>MakeCrew(pair.Item1,pair.Item2)));
Check("Invalid enum rejected",()=>Reject<ArgumentException>(()=>MakeCrew((EmploymentType)99,25)));
Check("Crew successful change of employment type",()=>{var c=MakeCrew();c.UpdateDetails(15.5m,EmploymentType.PartTime,24);Require(c.HourlyRate==15.5m && c.EmploymentType==EmploymentType.PartTime && c.WeeklyHours==24 && c.Role==Role.Crew);});
Check("Crew failed update retains all fields",()=>{var c=MakeCrew();Reject<ArgumentOutOfRangeException>(()=>c.UpdateDetails(99m,EmploymentType.PartTime,25));Require(c.HourlyRate==20m && c.EmploymentType==EmploymentType.FullTime && c.WeeklyHours==25);});
Check("Vendor distinguishes contact and business",()=>Require(MakeVendor().Name=="Jordan" && MakeVendor().BusinessName=="Kitchen" && MakeVendor().Role==Role.Vendor));
Check("Vendor successful update",()=>{var v=MakeVendor();v.UpdateDetails(" Goods ",new[]{drinks,merch,accessories});Require(v.BusinessName=="Goods" && v.Categories[2].CategoryId==4);});
foreach (ProductCategory[] invalid in new[] { Array.Empty<ProductCategory>(),new[]{food,drinks},new[]{food,drinks,merch,accessories},new[]{food,drinks,new ProductCategory(1,"Duplicate")},new ProductCategory[]{food,drinks,null!} })
    Check($"Invalid category collection size {invalid.Length}",()=>Reject<ArgumentException>(()=>MakeVendor().UpdateDetails("Shop",invalid)));
Check("Null category list rejected",()=>Reject<ArgumentNullException>(()=>MakeVendor().UpdateDetails("Shop",null!)));
Check("Empty business rejected",()=>Reject<ArgumentException>(()=>MakeVendor().UpdateDetails(" ",new[]{food,drinks,merch})));
Check("Long business rejected",()=>Reject<ArgumentException>(()=>MakeVendor().UpdateDetails(new string('b',201),new[]{food,drinks,merch})));
Check("Business length boundary accepted",()=>{var v=MakeVendor();v.UpdateDetails(new string('b',200),new[]{food,drinks,merch});Require(v.BusinessName.Length==200);});
Check("Vendor failed update is atomic",()=>{var v=MakeVendor();Reject<ArgumentException>(()=>v.UpdateDetails("Changed",new[]{food}));Require(v.BusinessName=="Kitchen" && v.Categories.Count==3);});
Check("Input category list is copied",()=>{var list=new List<ProductCategory>{food,drinks,merch};var v=MakeVendor();v.UpdateDetails("Shop",list);list.Clear();Require(v.Categories.Count==3);});
Check("Category getter blocks mutation",()=>Reject<NotSupportedException>(()=>((IList<ProductCategory>)MakeVendor().Categories).Clear()));
foreach (decimal valid in new[]{0m, -10m, 99999999.99m, -99999999.99m, 1.230m})
    Check($"Valid decimal {valid}",()=>{var p=MakePerformer();p.UpdateDetails(valid,new[]{rock,pop});Require(p.Fee==valid);});
foreach (decimal invalid in new[]{100000000m,-100000000m,1.234m})
{
    Check($"Invalid performer decimal {invalid}",()=>Reject<ArgumentException>(()=>MakePerformer().UpdateDetails(invalid,new[]{rock,pop})));
    Check($"Invalid crew decimal {invalid}",()=>Reject<ArgumentException>(()=>MakeCrew().UpdateDetails(invalid,EmploymentType.FullTime,25)));
}
Check("Invalid catalogue IDs",()=>{Reject<ArgumentOutOfRangeException>(()=>new Genre(0,"Rock"));Reject<ArgumentOutOfRangeException>(()=>new ProductCategory(-1,"Food"));});
Check("Invalid catalogue names",()=>{Reject<ArgumentException>(()=>new Genre(1," "));Reject<ArgumentException>(()=>new ProductCategory(1,new string('c',81)));});
Check("Catalogue name boundary",()=>Require(new Genre(1,new string('g',80)).Name.Length==80));
Check("Polymorphic role details",()=>
{
    List<Person> people = new(){MakePerformer(),MakeCrew(),MakeVendor()};
    Require(people[0].GetRoleDetails()=="Fee: 1500.00; Genres: Rock, Pop");
    Require(people[1].GetRoleDetails()=="Hourly rate: 20.00; Employment: FullTime; Weekly hours: 25");
    Require(people[2].GetRoleDetails()=="Business: Kitchen; Categories: Food, Drinks, Merchandise");
});
Console.WriteLine($"\nDOMAIN RESULT: {passed} passed; {failed} failed. In-memory domain checks only.");
var menu = MenuChecks.Run();
passed += menu.Passed;
failed += menu.Failed;
var reads = ReadRecordsChecks.Run();
passed += reads.Passed;
failed += reads.Failed;
var roles = RoleChecks.Run();
passed += roles.Passed;
failed += roles.Failed;
var adds = AddChecks.Run();
passed += adds.Passed;
failed += adds.Failed;
var changes = ChangeChecks.Run();
passed += changes.Passed;
failed += changes.Failed;
var searches = SearchChecks.Run();
passed += searches.Passed;
failed += searches.Failed;
Console.WriteLine($"\nRESULT: {passed} passed; {failed} failed. Offline checks only; live MySQL is separate.");
return failed == 0 ? 0 : 1;
// END AI-GENERATED CODE QUOTATION "
