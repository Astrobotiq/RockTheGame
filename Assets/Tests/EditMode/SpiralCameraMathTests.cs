using System;
using New_Scripts.Player;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class SpiralCameraMathTests
    {
        private const float Aspect = 16f / 9f;

        [Test]
        public void FitCircleOrtho_Landscape_UsesHeight()
        {
            // (6 + 1.5) / 0.7 = 10.714: yatay ekranda yükseklik sınırlar
            float size = SpiralCameraMath.FitCircleOrtho(6f, Aspect, 0.7f, 1.5f);
            Assert.That(size, Is.EqualTo(7.5f / 0.7f).Within(1e-4f));
        }

        [Test]
        public void FitCircleOrtho_Portrait_UsesWidth()
        {
            float landscape = SpiralCameraMath.FitCircleOrtho(6f, Aspect, 0.7f, 1.5f);
            float portrait = SpiralCameraMath.FitCircleOrtho(6f, 0.5f, 0.7f, 1.5f);
            Assert.That(portrait, Is.EqualTo(landscape * 2f).Within(1e-4f));
        }

        [Test]
        public void MaxOrthoInBounds_WideRoom_LimitedByHeight()
        {
            float max = SpiralCameraMath.MaxOrthoInBounds(new Rect(0f, 0f, 100f, 20f), Aspect);
            Assert.That(max, Is.EqualTo(9.5f).Within(1e-4f));
        }

        [Test]
        public void MaxOrthoInBounds_TallRoom_LimitedByWidth()
        {
            // 20 / 2 / 1.777 = 5.625, kilit payı 0.5
            float max = SpiralCameraMath.MaxOrthoInBounds(new Rect(0f, 0f, 20f, 100f), Aspect);
            Assert.That(max, Is.EqualTo(5.125f).Within(1e-4f));
        }

        [Test]
        public void TargetOrtho_LockMarginNeverPushesBelowBase()
        {
            // Sınır 24.4 birim yüksek: üst sınır 11.7, taban 12 korunur
            float max = SpiralCameraMath.MaxOrthoInBounds(new Rect(0f, 0f, 100f, 24.4f), Aspect);
            Assert.That(SpiralCameraMath.TargetOrtho(12f, 1.1f, 16.4f, max), Is.EqualTo(12f).Within(1e-4f));
        }

        [Test]
        public void TargetOrtho_SmallCircle_AppliesMinZoom()
        {
            Assert.That(SpiralCameraMath.TargetOrtho(12f, 1.1f, 10.7f, 50f), Is.EqualTo(13.2f).Within(1e-4f));
        }

        [Test]
        public void TargetOrtho_BigCircle_UsesFit()
        {
            Assert.That(SpiralCameraMath.TargetOrtho(12f, 1.1f, 16.4f, 50f), Is.EqualTo(16.4f).Within(1e-4f));
        }

        [Test]
        public void TargetOrtho_CappedByRoom()
        {
            Assert.That(SpiralCameraMath.TargetOrtho(12f, 1.1f, 16.4f, 14f), Is.EqualTo(14f).Within(1e-4f));
        }

        [Test]
        public void TargetOrtho_NeverBelowBase()
        {
            // Oda tabandan küçükse yakınlaşma yok
            Assert.That(SpiralCameraMath.TargetOrtho(12f, 1.1f, 16.4f, 9f), Is.EqualTo(12f).Within(1e-4f));
        }

        [Test]
        public void Focus_CircleFits_ReturnsAnchor()
        {
            Vector2 focus = SpiralCameraMath.Focus(Vector2.zero, new Vector2(6f, 0f), 6f, 12f, Aspect, 1.5f);
            Assert.That(focus.x, Is.EqualTo(0f).Within(1e-5f));
            Assert.That(focus.y, Is.EqualTo(0f).Within(1e-5f));
        }

        [Test]
        public void Focus_CircleTooBig_PlayerStaysInsideMargin()
        {
            // Yarı yükseklik 10, pay 1.5: oyuncu odaktan en fazla 8.5 uzakta kalmalı
            var player = new Vector2(0f, 12f);
            Vector2 focus = SpiralCameraMath.Focus(Vector2.zero, player, 12f, 10f, Aspect, 1.5f);
            Assert.That(Vector2.Distance(focus, player), Is.EqualTo(8.5f).Within(1e-4f));
        }

        [Test]
        public void ShrinkToFit_AllCornersInside_Unchanged()
        {
            Func<Vector2, bool> inside = p => new Rect(-100f, -100f, 200f, 200f).Contains(p);
            float size = SpiralCameraMath.ShrinkToFit(Vector2.zero, 13f, 12f, Aspect, inside, 6);
            Assert.That(size, Is.EqualTo(13f).Within(1e-5f));
        }

        [Test]
        public void ShrinkToFit_LShape_ShrinksBelowStart_NotBelowMin()
        {
            // L oda: yatay kol 40x10, dikey kol 10x40; odak köşede
            var horizontal = new Rect(0f, 0f, 40f, 10f);
            var vertical = new Rect(0f, 0f, 10f, 40f);
            Func<Vector2, bool> inside = p => horizontal.Contains(p) || vertical.Contains(p);
            var center = new Vector2(5f, 5f);

            float size = SpiralCameraMath.ShrinkToFit(center, 8f, 2f, Aspect, inside, 6);

            Assert.That(size, Is.LessThan(8f));
            Assert.That(size, Is.GreaterThanOrEqualTo(2f));
            float hw = size * Aspect;
            Assert.That(inside(center + new Vector2(-hw, -size)), Is.True);
            Assert.That(inside(center + new Vector2(hw, -size)), Is.True);
            Assert.That(inside(center + new Vector2(-hw, size)), Is.True);
            Assert.That(inside(center + new Vector2(hw, size)), Is.True);
        }

        [Test]
        public void ShrinkToFit_NothingFits_ReturnsMin()
        {
            float size = SpiralCameraMath.ShrinkToFit(Vector2.zero, 13f, 12f, Aspect, _ => false, 6);
            Assert.That(size, Is.EqualTo(12f).Within(1e-5f));
        }
    }
}
