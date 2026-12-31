using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RearrangedS282
{
	public enum WheelArrangementType
	{
		s440 = 0,
		s442,
		s444,
		s460,
		s462,
		s464,
		s080,
		s082,
		s084,
		s280,
		s282,
		s284,
		s280Big,
		s282Big,
		s284Big,
		s480,
		s482,
		s484,
		s0100,
		s0102,
		s0104,
		s2100,
		s2102,
		s2104,
		s4100,
		s4102,
		s4104,
		s0120,
		s2120,
		s2122,
		s4122,
		s2442,
		s4444,
		s404,
		s260 = 34,
		s240 = 35,
		s222 = 36,
		s2662 = 37,
		s22222 = 38,
		s4144 = 39,
		s02220 = 40,
		s08880 = 41,
		s2680 = 42,
		s28882 = 43,
		s262 = 44,
		s2660 = 45,
		s210102 = 46,
		s24440 = 47,
		s482Big = 48,
		s462Scotch = 49,
		s4664LittleBoy = 50,
		s462Alternate = 51,
		s0660 = 52,
		s686 = 53,
		s422 = 54,
		s2882Simple = 55,
		s686Turbine = 56,
		s4884FatFellow = 57,
		s264 = 58,
		s264T = 59,
		s282T = 60,
		/*s2680,
		s4664*/
	}

	public static class WheelArrangement
	{
		// James, 15 Dec 2026: the Little Boy and Fat Fellow take the girder package as well
		// (the Fat Fellow's nose fittings travel with its smokebox, BodyAdvance).
		internal static bool UsesArticulatedGirder(int id) => IsArticulatedId(id);

		internal static bool UsesTrucklessGirder(int id) =>
			id == (int)WheelArrangementType.s0660 || id == (int)WheelArrangementType.s08880 ||
			id == (int)WheelArrangementType.s02220;

		// Legacy numeric IDs and name-table positions are save compatibility data.
		// IDs 31/32/37/38/40-43/45/46 identify articulated conversions; ID 33 is the unpowered novelty.
		// New conventional IDs are appended; never insert into the legacy range.
		public static bool IsStandardId(int id) => id >= 0 && id <= (int)WheelArrangementType.s4122;
		public static bool IsConventionalId(int id) => IsStandardId(id) ||
			(id >= (int)WheelArrangementType.s260 && id <= (int)WheelArrangementType.s222) || id == (int)WheelArrangementType.s4144 ||
			id == (int)WheelArrangementType.s262 || id == (int)WheelArrangementType.s482Big || IsScotchGliderVariant(id) || id == (int)WheelArrangementType.s686 ||
			id == (int)WheelArrangementType.s422
#if B99_TURBINE_TRIAL
			|| id == (int)WheelArrangementType.s686Turbine || id == (int)WheelArrangementType.s264 || IsTank(id)
#endif
			;
		// The 2-2-2 Super Single and its 4-2-2 bogie variant (James, 26 Nov 2026) share the single
		// giant driver, Stirling bodywork, motion and reverser; only the leading carrying wheels differ.
		// The two side-tank engines share one vehicle, cab, bunker and stores (TankVehicle, TankBody, TankSupplies).
		internal static bool IsTank(int id) =>
#if B99_TURBINE_TRIAL
			id == (int)WheelArrangementType.s264T || id == (int)WheelArrangementType.s282T;
#else
			false;
#endif
		// The 2-6-4's motion: native driver 1 hidden, so the main rod turns the second visible axle.
		internal static bool IsAdriaticDrive(int id) =>
#if B99_TURBINE_TRIAL
			id == (int)WheelArrangementType.s264 || IsTank(id);
#else
			false;
#endif
		internal static bool IsSingleDriver(int id) => id == (int)WheelArrangementType.s222 || id == (int)WheelArrangementType.s422;
		internal static bool IsScotchGliderVariant(int id) => id == (int)WheelArrangementType.s462Scotch || id == (int)WheelArrangementType.s462Alternate;
        internal static bool IsZeroLeadingConventional(int id) =>
            (id >= (int)WheelArrangementType.s080 && id <= (int)WheelArrangementType.s084) ||
            (id >= (int)WheelArrangementType.s0100 && id <= (int)WheelArrangementType.s0104) ||
            id == (int)WheelArrangementType.s0120;
		public static bool IsArticulatedId(int id) => id == (int)WheelArrangementType.s2442 || id == (int)WheelArrangementType.s4444 ||
			id == (int)WheelArrangementType.s2662 || id == (int)WheelArrangementType.s22222 || id == (int)WheelArrangementType.s02220 ||
			id == (int)WheelArrangementType.s08880 || id == (int)WheelArrangementType.s2680 || id == (int)WheelArrangementType.s28882 ||
			id == (int)WheelArrangementType.s2660 || id == (int)WheelArrangementType.s210102 || id == (int)WheelArrangementType.s24440 ||
			id == (int)WheelArrangementType.s4664LittleBoy || id == (int)WheelArrangementType.s0660 ||
			id == (int)WheelArrangementType.s2882Simple || IsFatFellow(id);
		internal static bool IsFatFellow(int id) =>
#if B99_TURBINE_TRIAL
			id == (int)WheelArrangementType.s4884FatFellow;
#else
			false;
#endif
		public static bool IsSupportedId(int id) => IsConventionalId(id) || IsArticulatedId(id) || id == (int)WheelArrangementType.s404;
#if B99_TURBINE_TRIAL
		public const int SupportedCount = 61;
#else
		public const int SupportedCount = 56;
#endif

		// Wheels physically on the locomotive car. The 2-8-8-8-2's third engine
		// and trailing truck ride under the tender, a separate car.
		public static int[] LocomotiveWheels(int id) =>
			(id == (int)WheelArrangementType.s28882 ? "2-8-8-0" : WheelArrangementNames[id].Split(' ')[0].TrimEnd('T'))
			.Split('-').Select(int.Parse).ToArray();

		public static int NormalizeSavedId(int id) => IsStandardId(id) ? id : (int)WheelArrangementType.s282;

		public static int NextStandardId(int id, int direction)
		{
			int count = (int)WheelArrangementType.s4122 + 1;
			return (NormalizeSavedId(id) + (direction < 0 ? count - 1 : 1)) % count;
		}

		public static bool IsRuntimeId(int id)
		{
#if B99_STAGE2
			return id == (int)WheelArrangementType.s282 || id == (int)WheelArrangementType.s284;
#else
			return IsSupportedId(id);
#endif
		}

		public static int NextRuntimeId(int id, int direction)
		{
#if B99_STAGE2
			return id == (int)WheelArrangementType.s282 ? (int)WheelArrangementType.s284 : (int)WheelArrangementType.s282;
#else
			int current = IsSupportedId(id) ? id : (int)WheelArrangementType.s282;
			return (current + (direction < 0 ? SupportedCount - 1 : 1)) % SupportedCount;
#endif
		}

		//The idea here is that the values of the enum WheelArrangementType can be
		//used as indices for the array WheelArrangementNames.
		//Ideally I would have used an enum with a string value (like in Rust), or
		//a union (like in C or C++), but C# doesn't support either.

		public static readonly string[] WheelArrangementNames =
		{
			"4-4-0 American",
			"4-4-2 Atlantic",
			"4-4-4 Reading",
			"4-6-0 Ten-wheeler",
			"4-6-2 Pacific",
			"4-6-4 Hudson",
			"0-8-0 Eight-wheel switcher",
			"0-8-2",
			"0-8-4",
			"2-8-0 Consolidation",
			"2-8-2 Mikado",
			"2-8-4 Berkshire",
			"2-8-0 High-speed Consolidation",
			"2-8-2 High-speed Mikado",
			"2-8-4 High-speed Berkshire",
			"4-8-0 Twelve wheeler",
			"4-8-2 Mountain",
			"4-8-4 Northern",
			"0-10-0 Ten-wheel switcher",
			"0-10-2 Union",
			"0-10-4",
			"2-10-0 Decapod",
			"2-10-2 Santa Fe",
			"2-10-4 Texas",
			"4-10-0 Mastodon",
			"4-10-2 Southern Pacific",
			"4-10-4",
			"0-12-0 Twelve-wheel switcher",
			"2-12-0",
			"2-12-2",
			"4-12-2 Union Pacific",
			"2-4-4-2 Articulated",
			"4-4-4-4 Articulated",
			"4-0-4 Drivers not found",
			"2-6-0 Mogul",
			"2-4-0",
			"2-2-2 Super Single",
			"2-6-6-2 Articulated Mallet",
			"2-2-2-2-2 Articulated Triplex",
			"4-14-4",
			"0-2-2-2-0 Articulated Triplex",
			"0-8-8-0 Angus",
			"2-6-8-0 Gt. Northern",
			"2-8-8-8-2 Erie Triplex",
			"2-6-2 Prairie",
			"2-6-6-0 Articulated Mallet",
			"2-10-10-2 Articulated Mallet",
			"2-4-4-4-0 Articulated Triplex",
			"4-8-2 Express",
			"4-6-2 Scotch Glider",
			"4-6-6-4 Little Boy",
			"4-6-2 Alternate",
			"0-6-6-0",
			"6-8-6 Easy Rider",
			"4-2-2 Stirling Single",
			"2-8-8-2 Simple Simon",
#if B99_TURBINE_TRIAL
			"6-8-6 S2 Turbine Conversion",
			"4-8-8-4 Fat Fellow",
			"2-6-4 Adriatic",
			"2-6-4T Tank Engine",
			"2-8-2T Mikado Tank",
#endif
			/*"2-6-8-0",
			"4-6-6-4 Challenger"*/
		};

		public static readonly float[] NumOfNondrivenWheels =
		{
			4,//"4-4-0 American",
			6,//"4-4-2 Atlantic",
			8,//"4-4-4 Reading",
			4,//"4-6-0 Ten-wheeler",
			6,//"4-6-2 Pacific",
			8,//"4-6-4 Hudson",
			0,//"0-8-0 Eight-wheel switcher",
			2,//"0-8-2",
			4,//"0-8-4",
			2,//"2-8-0 Consolidation",
			4,//"2-8-2 Mikado",
			6,//"2-8-4 Berkshire",
			2,//"2-8-0 High-speed Consolidation",
			4,//"2-8-2 High-speed Mikado",
			6,//"2-8-4 High-speed Berkshire",
			4,//"4-8-0 Twelve wheeler",
			6,//"4-8-2 Mountain",
			8,//"4-8-4 Northern",
			0,//"0-10-0 Ten-wheel switcher",
			2,//"0-10-2 Union",
			4,//"0-10-4",
			2,//"2-10-0 Decapod",
			4,//"2-10-2 Santa Fe",
			6,//"2-10-4 Texas",
			4,//"4-10-0 Mastodon",
			6,//"4-10-2 Southern Pacific",
			8,//"4-10-4",
			0,//"0-12-0 Twelve-wheel switcher",
			2,//"2-12-0",
			4,//"2-12-2",
			6,//"4-12-2 Union Pacific",
			4,//"2-4-4-2",
			8,//"4-4-4-4",
			8,//"4-0-4",
			2,//"2-6-0 Mogul",
			2,//"2-4-0",
			4,//"2-2-2 Super Single",
			4,//"2-6-6-2 Articulated Mallet",
			4,//"2-2-2-2-2 Articulated Triplex",
			8,//"4-14-4",
			0,//"0-2-2-2-0 Articulated Triplex",
			0,//"0-8-8-0 Angus",
			2,//"2-6-8-0 Gt. Northern",
			4,//"2-8-8-8-2 Erie Triplex",
			4,//"2-6-2 Prairie",
			2,//"2-6-6-0 Articulated Mallet",
			4,//"2-10-10-2 Articulated Mallet",
			2,//"2-4-4-4-0 Articulated Triplex",
			6,//"4-8-2 Express",
			6,//"4-6-2 Scotch Glider",
			8,//"4-6-6-4 Little Boy",
			6,//"4-6-2 Alternate",
			0,//"0-6-6-0",
			12,//"6-8-6 Easy Rider",
			6,//"4-2-2 Stirling Single",
			4,//"2-8-8-2 Simple Simon",
#if B99_TURBINE_TRIAL
			12,//"6-8-6 S2 Turbine Conversion",
			8,//"4-8-8-4 Fat Fellow",
			6,//"2-6-4 Adriatic",
			6,//"2-6-4T Tank Engine",
			4,//"2-8-2T Mikado Tank",
#endif
		};
	}
}
