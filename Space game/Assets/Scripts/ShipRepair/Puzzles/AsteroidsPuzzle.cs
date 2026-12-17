using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Click the asteroids drifting across the screen to destroy them.
public class AsteroidsPuzzle : ShipPuzzle
{
    private const int Target = 8;
    private const int MaxOnScreen = 4;
    private const float SpawnInterval = 0.8f;
    private const float ExplosionTime = 0.3f;

    private class Asteroid
    {
        public RectTransform Rect;
        public Vector2 Velocity;
        public float Spin;
    }

    private class Explosion
    {
        public Image Image;
        public float Age;
    }

    private readonly List<Asteroid> asteroids = new List<Asteroid>();
    private readonly List<Explosion> explosions = new List<Explosion>();
    private float spawnTimer;
    private int destroyed;

    public override string Title => "CLEAR ASTEROIDS";
    public override string Instructions => "Click the asteroids to destroy them before they drift past.";

    protected override void Build()
    {
        for (int i = 0; i < 45; i++)
        {
            Vector2 position = new Vector2(Random.Range(-HalfSize.x, HalfSize.x), Random.Range(-HalfSize.y, HalfSize.y));
            float size = Random.Range(2f, 4f);
            AddImage("Star", Area, new Color(1f, 1f, 1f, Random.Range(0.15f, 0.5f)), position, new Vector2(size, size), circle: true);
        }

        AddImage("Crosshair H", Area, UIFactory.WithAlpha(UIFactory.AccentColor, 0.15f), Vector2.zero, new Vector2(60f, 2f));
        AddImage("Crosshair V", Area, UIFactory.WithAlpha(UIFactory.AccentColor, 0.15f), Vector2.zero, new Vector2(2f, 60f));

        SetStatus("Destroyed 0 / " + Target);
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;

        if (!IsSolved)
        {
            spawnTimer -= dt;
            if (spawnTimer <= 0f && asteroids.Count < MaxOnScreen)
            {
                Spawn();
                spawnTimer = SpawnInterval;
            }
        }

        for (int i = asteroids.Count - 1; i >= 0; i--)
        {
            Asteroid asteroid = asteroids[i];
            asteroid.Rect.anchoredPosition += asteroid.Velocity * dt;
            asteroid.Rect.Rotate(0f, 0f, asteroid.Spin * dt);

            // Missed asteroids just leave; there's no penalty.
            if (asteroid.Rect.anchoredPosition.x < -HalfSize.x - 60f)
            {
                Destroy(asteroid.Rect.gameObject);
                asteroids.RemoveAt(i);
            }
        }

        for (int i = explosions.Count - 1; i >= 0; i--)
        {
            Explosion explosion = explosions[i];
            explosion.Age += dt;
            float t = explosion.Age / ExplosionTime;
            explosion.Image.rectTransform.localScale = Vector3.one * (1f + t);
            explosion.Image.color = new Color(1f, 0.6f, 0.2f, 1f - t);

            if (t >= 1f)
            {
                Destroy(explosion.Image.gameObject);
                explosions.RemoveAt(i);
            }
        }
    }

    private void Spawn()
    {
        float size = Random.Range(48f, 74f);
        Vector2 start = new Vector2(HalfSize.x + size, Random.Range(-HalfSize.y + 50f, HalfSize.y - 50f));
        float shade = Random.Range(0.45f, 0.6f);

        Image rock = AddImage("Asteroid", Area, new Color(shade, shade * 0.92f, shade * 0.85f), start, new Vector2(size, size), circle: true, clickable: true);
        AddImage("Crater", rock.transform, new Color(0f, 0f, 0f, 0.25f), new Vector2(size * 0.15f, size * 0.12f), Vector2.one * size * 0.3f, circle: true);
        AddImage("Crater", rock.transform, new Color(0f, 0f, 0f, 0.2f), new Vector2(-size * 0.18f, -size * 0.15f), Vector2.one * size * 0.2f, circle: true);

        var asteroid = new Asteroid
        {
            Rect = rock.rectTransform,
            Velocity = new Vector2(-Random.Range(110f, 170f), Random.Range(-25f, 25f)),
            Spin = Random.Range(-90f, 90f)
        };
        asteroids.Add(asteroid);

        UIPointer.On(rock).Down = e => Shoot(asteroid);
    }

    private void Shoot(Asteroid asteroid)
    {
        if (IsSolved)
            return;

        AudioManager.Play(Sfx.Laser, 0.7f);
        AudioManager.Play(Sfx.Explosion, 0.6f);

        Image blast = AddImage("Explosion", Area, new Color(1f, 0.6f, 0.2f), asteroid.Rect.anchoredPosition, asteroid.Rect.sizeDelta, circle: true);
        explosions.Add(new Explosion { Image = blast });

        asteroids.Remove(asteroid);
        Destroy(asteroid.Rect.gameObject);

        destroyed++;
        SetStatus("Destroyed " + destroyed + " / " + Target);
        if (destroyed >= Target)
            Solve();
    }
}
