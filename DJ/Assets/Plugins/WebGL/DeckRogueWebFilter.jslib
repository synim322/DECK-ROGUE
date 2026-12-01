// Unity 6000 WebGL builds source -> gain -> destination and rewires that in
// configurePanningNodes on every play. Splice one low-pass per stem channel:
// source -> BiquadFilterNode (lowpass) -> gain -> destination.
// Stems of one deck share a cutoff and Q. Decks do not share a filter.
mergeInto(LibraryManager.library, {
  $DeckRogueFilter: {
    beforeKeys: null,
    deck: 0,
    stem: 0,
    channels: [],
    targets: []
  },

  DeckRogue_BeginChannel__deps: ['$WEBAudio', '$DeckRogueFilter'],
  DeckRogue_BeginChannel: function (deck, stem) {
    try {
      DeckRogueFilter.deck = deck | 0;
      DeckRogueFilter.stem = stem | 0;
      DeckRogueFilter.beforeKeys = null;
      if (typeof WEBAudio === 'undefined' || !WEBAudio || !WEBAudio.audioInstances)
        return;
      DeckRogueFilter.beforeKeys = Object.keys(WEBAudio.audioInstances);
    } catch (e) {
      DeckRogueFilter.beforeKeys = null;
    }
  },

  DeckRogue_CaptureChannel__deps: ['$WEBAudio', '$DeckRogueFilter'],
  DeckRogue_CaptureChannel: function () {
    try {
      var before = DeckRogueFilter.beforeKeys;
      DeckRogueFilter.beforeKeys = null;
      if (!before || typeof WEBAudio === 'undefined' || !WEBAudio || !WEBAudio.audioInstances || !WEBAudio.audioContext)
        return;

      var seen = {};
      var i;
      for (i = 0; i < before.length; i++)
        seen[before[i]] = 1;

      var deck = DeckRogueFilter.deck | 0;
      var stem = DeckRogueFilter.stem | 0;
      if (deck < 0)
        return;

      var keys = Object.keys(WEBAudio.audioInstances);
      var channel = null;
      for (i = 0; i < keys.length; i++) {
        if (seen[keys[i]])
          continue;
        var candidate = WEBAudio.audioInstances[keys[i]];
        if (candidate && typeof candidate.configurePanningNodes === 'function') {
          channel = candidate;
          break;
        }
      }
      if (!channel || channel.deckRogueFilter)
        return;

      var filter = WEBAudio.audioContext.createBiquadFilter();
      filter.type = 'lowpass';
      filter.frequency.value = 22000;
      filter.Q.value = 1;
      channel.deckRogueFilter = filter;
      channel.deckRogueDeck = deck;
      channel.deckRogueStem = stem;

      if (!DeckRogueFilter.channels[deck])
        DeckRogueFilter.channels[deck] = [];
      DeckRogueFilter.channels[deck].push(channel);

      var previousConfigure = channel.configurePanningNodes;
      channel.configurePanningNodes = function () {
        if (typeof previousConfigure === 'function')
          previousConfigure.call(this);
        try {
          var node = this.deckRogueFilter;
          var source = this.source;
          if (this.spatialBlendLevel != 0 || !node || !source || source.isPausedMockNode)
            return;
          if (typeof source.disconnect !== 'function' || typeof source.connect !== 'function')
            return;
          // 2D graph was source -> gain -> destination. Insert the biquad.
          // Leave gain -> destination alone; the original method just wired it.
          try { source.disconnect(); } catch (ignored) {}
          source.connect(node);
          try { node.disconnect(); } catch (ignored) {}
          node.connect(this.gain);
        } catch (spliceError) {}
      };

      var previousRelease = channel.release;
      channel.release = function () {
        try {
          if (this.deckRogueFilter && typeof this.deckRogueFilter.disconnect === 'function')
            this.deckRogueFilter.disconnect();
        } catch (ignored) {}
        try {
          var list = DeckRogueFilter.channels[this.deckRogueDeck];
          if (list) {
            for (var n = list.length - 1; n >= 0; n--) {
              if (list[n] === this)
                list.splice(n, 1);
            }
          }
        } catch (ignored) {}
        if (typeof previousRelease === 'function')
          previousRelease.call(this);
      };

      var target = DeckRogueFilter.targets[deck];
      if (target) {
        try {
          var now = WEBAudio.audioContext.currentTime;
          filter.frequency.setTargetAtTime(target.hz, now, 0.02);
          filter.Q.setTargetAtTime(target.q, now, 0.02);
        } catch (ignored) {}
      }

      if (channel.source && !channel.source.isPausedMockNode) {
        try { channel.configurePanningNodes(); } catch (ignored) {}
      }
    } catch (e) {}
  },

  DeckRogue_SetDeckFilter__deps: ['$WEBAudio', '$DeckRogueFilter'],
  DeckRogue_SetDeckFilter: function (deck, cutoffHz, q) {
    try {
      if (typeof WEBAudio === 'undefined' || !WEBAudio || !WEBAudio.audioContext)
        return;
      var deckIndex = deck | 0;
      if (deckIndex < 0)
        return;
      var hz = +cutoffHz;
      var qq = +q;
      if (!isFinite(hz) || hz < 0 || !isFinite(qq) || qq <= 0)
        return;

      var prev = DeckRogueFilter.targets[deckIndex];
      if (prev && prev.hz === hz && prev.q === qq)
        return;
      DeckRogueFilter.targets[deckIndex] = { hz: hz, q: qq };

      var list = DeckRogueFilter.channels[deckIndex];
      if (!list)
        return;
      var now = WEBAudio.audioContext.currentTime;
      if (typeof now !== 'number' || !isFinite(now))
        return;
      for (var i = 0; i < list.length; i++) {
        var ch = list[i];
        if (!ch || !ch.deckRogueFilter)
          continue;
        try {
          ch.deckRogueFilter.frequency.setTargetAtTime(hz, now, 0.02);
          ch.deckRogueFilter.Q.setTargetAtTime(qq, now, 0.02);
        } catch (ignored) {}
      }
    } catch (e) {}
  }
});
