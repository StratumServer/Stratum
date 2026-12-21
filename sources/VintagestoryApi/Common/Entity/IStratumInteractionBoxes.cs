using Vintagestory.API.MathTools;

namespace Vintagestory.API.Common.Entities;

/// <summary>
/// An entity behavior whose entity is bigger than its selection box, such as a boat whose hull is
/// several collision boxes. Server reach checks also measure to these boxes, so a player standing
/// beside the far end of the entity can still click it.
/// </summary>
public interface IStratumInteractionBoxes
{
	/// <summary>Boxes relative to the entity position, turned to its current yaw. Null or empty when there are none.</summary>
	Cuboidd[] StratumInteractionBoxes();
}
