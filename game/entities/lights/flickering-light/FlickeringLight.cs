using Godot;
using System;

public partial class FlickeringLight : PointLight2D
{
	[Export] public float LightStrength = 2.0f;

	/// <summary>Off for steady light, like daylight through a window: the energy set in the scene stays.</summary>
	[Export] public bool Flickers = true;

	private FastNoiseLite _noise;

	private int _value;
	private int _maxValue = 1000000;

	public override void _Ready()
	{
		_noise = new FastNoiseLite();
		_value = new Random().Next() % 1000000;
		SetProcess(Flickers);
	}

	public override void _Process(double delta)
	{
		_value ++;
		_value = _value % _maxValue;

		Energy = 2 + _noise.GetNoise1D(_value) * LightStrength;
	}
}
