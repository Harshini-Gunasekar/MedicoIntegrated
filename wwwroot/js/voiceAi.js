window.MedicoSpeech = {
    recognition: null,
    isListening: false,
    keepAlive: false,
    isPaused: false,

    startListening: function (dotNetRef, language, continuous) {
        var SpeechRecognition = window.SpeechRecognition || window.webkitSpeechRecognition;
        if (!SpeechRecognition) {
            alert("Speech recognition is not supported in this browser. Please use Google Chrome or Microsoft Edge.");
            return false;
        }

        this.keepAlive = false;
        this.isPaused = false;
        if (this.recognition) {
            try { this.recognition.stop(); } catch (e) {}
        }

        this.recognition = new SpeechRecognition();
        this.recognition.continuous = !!continuous;
        this.recognition.interimResults = true;
        this.recognition.lang = language || 'en-IN';

        var self = this;
        this.isListening = true;
        this.keepAlive = !!continuous;
        this.lastFinalIndex = 0;
        this.pendingInterim = '';

        this.recognition.onresult = function (event) {
            var newFinal = '';
            var interim = '';
            for (var i = self.lastFinalIndex; i < event.results.length; i++) {
                var piece = event.results[i][0].transcript;
                if (event.results[i].isFinal) {
                    newFinal += piece + ' ';
                    self.lastFinalIndex = i + 1;
                } else {
                    interim += piece;
                }
            }
            self.pendingInterim = interim.trim();
            self.lastTranscriptHint = (self.lastTranscriptHint ? self.lastTranscriptHint + ' ' : '') + (newFinal.trim() || '');
            if (newFinal.trim()) {
                dotNetRef.invokeMethodAsync('OnSpeechTranscript', newFinal.trim(), true);
            }
            dotNetRef.invokeMethodAsync('OnSpeechTranscript', self.pendingInterim, false);
        };

        this.recognition.onerror = function (event) {
            console.warn('Speech recognition error:', event.error);
            // Ignore transient no-speech pauses when continuous keepAlive is active
            if (self.keepAlive && (event.error === 'no-speech' || event.error === 'aborted')) {
                return;
            }
            self.isListening = false;
            self.keepAlive = false;
            dotNetRef.invokeMethodAsync('OnSpeechError', event.error);
        };

        this.recognition.onend = function () {
            if (self.pendingInterim) {
                dotNetRef.invokeMethodAsync('OnSpeechTranscript', self.pendingInterim, true);
                self.pendingInterim = '';
            }
            if (self.isPaused) {
                self.isListening = false;
                return;
            }
            if (self.keepAlive) {
                // Chrome auto-ended on a pause — reset index and immediately restart to keep capturing!
                self.lastFinalIndex = 0;
                try {
                    self.recognition.start();
                    return;
                } catch (err) {
                    console.warn('Restarting speech recognition failed:', err);
                }
            }
            self.isListening = false;
            dotNetRef.invokeMethodAsync('OnSpeechEnd');
        };

        try {
            this.recognition.start();
            return true;
        } catch (err) {
            console.error('Failed to start speech recognition:', err);
            self.keepAlive = false;
            self.isListening = false;
            return false;
        }
    },

    pauseListening: function () {
        this.isPaused = true;
        this.keepAlive = false;
        if (this.recognition) {
            try { this.recognition.stop(); } catch (e) {}
        }
        if (this.mediaRecorder && this.mediaRecorder.state === 'recording') {
            try { this.mediaRecorder.pause(); } catch (e) {}
        }
        this.isListening = false;
        return true;
    },

    resumeListening: function (dotNetRef, language) {
        this.isPaused = false;
        this.keepAlive = true;
        this.lastFinalIndex = 0;
        this.pendingInterim = '';
        if (this.mediaRecorder && this.mediaRecorder.state === 'paused') {
            try { this.mediaRecorder.resume(); } catch (e) {}
        }
        if (this.recognition) {
            try {
                this.recognition.lang = language || 'en-IN';
                this.recognition.start();
                this.isListening = true;
                return true;
            } catch (e) {
                console.warn('Resume recognition failed, restarting:', e);
            }
        }
        return this.startListening(dotNetRef, language, true);
    },

    stopListening: function () {
        this.isPaused = false;
        this.keepAlive = false;
        if (this.recognition) {
            try { this.recognition.stop(); } catch (e) {}
            this.isListening = false;
        }
    },

    speakText: function (text, language) {
        if ('speechSynthesis' in window) {
            window.speechSynthesis.cancel();

            var cleanText = text.replace(/<[^>]*>?/gm, '').replace(/\*\*/g, '').replace(/#/g, '').replace(/•/g, '');

            var utterance = new SpeechSynthesisUtterance(cleanText);
            utterance.lang = language || 'ta-IN';
            utterance.rate = 1.0;
            utterance.pitch = 1.0;

            window.speechSynthesis.speak(utterance);
        }
    },

    speakWithCallback: function (dotNetRef, text, language) {
        if (!('speechSynthesis' in window)) {
            if (dotNetRef) dotNetRef.invokeMethodAsync('OnTtsComplete');
            return;
        }
        window.speechSynthesis.cancel();
        var utterance = new SpeechSynthesisUtterance(text);
        utterance.lang = language || 'en-IN';
        utterance.rate = 1.03;
        utterance.onend = function () {
            if (dotNetRef) dotNetRef.invokeMethodAsync('OnTtsComplete');
        };
        utterance.onerror = function () {
            if (dotNetRef) dotNetRef.invokeMethodAsync('OnTtsComplete');
        };
        window.speechSynthesis.speak(utterance);
    },

    mediaRecorder: null,
    audioChunks: [],
    lastAudioUrl: null,
    lastAudioBlob: null,
    lastTranscriptHint: '',
    _liveSyncTimer: null,
    _liveSyncInFlight: false,

    startBackupRecording: async function (dotNetRef) {
        try {
            if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) return false;
            var stream = await navigator.mediaDevices.getUserMedia({ audio: true });
            this.audioChunks = [];
            this.lastAudioBlob = null;
            this.lastTranscriptHint = '';
            this._liveSyncInFlight = false;
            if (this._liveSyncTimer) { clearInterval(this._liveSyncTimer); this._liveSyncTimer = null; }
            this.mediaRecorder = new MediaRecorder(stream);
            var self = this;
            this.mediaRecorder.ondataavailable = function (e) {
                if (e.data && e.data.size > 0) self.audioChunks.push(e.data);
            };
            this.mediaRecorder.start(1000);

            if (dotNetRef) {
                this._liveSyncTimer = setInterval(async function () {
                    if (!self.mediaRecorder || self.mediaRecorder.state !== 'recording' || self.isPaused || self._liveSyncInFlight) return;
                    if (!self.audioChunks || self.audioChunks.length === 0) return;
                    self._liveSyncInFlight = true;
                    try {
                        var snapshotBlob = new Blob(self.audioChunks, { type: 'audio/webm' });
                        if (snapshotBlob.size > 0 && snapshotBlob.size <= 10 * 1024 * 1024) {
                            var fd = new FormData();
                            fd.append('transcript', (self.lastTranscriptHint || '') + ' ' + (self.pendingInterim || ''));
                            fd.append('audio', snapshotBlob, 'live.webm');
                            var res = await fetch('/api/voice/parse', { method: 'POST', body: fd });
                            if (res.ok) {
                                var data = await res.json();
                                if (data && data.ok && data.json && self.mediaRecorder && self.mediaRecorder.state === 'recording' && !self.isPaused) {
                                    await dotNetRef.invokeMethodAsync('OnLiveAiJson', data.json);
                                }
                            }
                        }
                    } catch (err) {
                    } finally {
                        self._liveSyncInFlight = false;
                    }
                }, 4000);
            }
            return true;
        } catch (e) {
            return false;
        }
    },

    stopBackupRecording: function () {
        var self = this;
        if (self._liveSyncTimer) { clearInterval(self._liveSyncTimer); self._liveSyncTimer = null; }
        return new Promise(function (resolve) {
            try {
                if (!self.mediaRecorder || self.mediaRecorder.state === 'inactive') {
                    resolve(!!self.lastAudioBlob);
                    return;
                }
                var mr = self.mediaRecorder;
                var stream = mr.stream;
                mr.onstop = function () {
                    try {
                        if (stream) stream.getTracks().forEach(function (t) { t.stop(); });
                        if (self.audioChunks.length > 0) {
                            var blob = new Blob(self.audioChunks, { type: 'audio/webm' });
                            self.lastAudioBlob = blob;
                            if (self.lastAudioUrl) URL.revokeObjectURL(self.lastAudioUrl);
                            self.lastAudioUrl = URL.createObjectURL(blob);
                            resolve(true);
                            return;
                        }
                    } catch (err) {}
                    resolve(false);
                };
                mr.stop();
            } catch (e) {
                resolve(false);
            }
        });
    },

    parseWithOpenRouterHttp: async function (transcript) {
        try {
            var fd = new FormData();
            fd.append('transcript', transcript || '');
            if (this.lastAudioBlob && this.lastAudioBlob.size > 0) {
                fd.append('audio', this.lastAudioBlob, 'voice.webm');
            }
            var res = await fetch('/api/voice/parse', { method: 'POST', body: fd });
            if (!res.ok) return null;
            var data = await res.json();
            return (data && data.ok && data.json) ? data.json : null;
        } catch (e) {
            console.warn('parseWithOpenRouterHttp failed:', e);
            return null;
        }
    },

    downloadLastAudioBackup: function (fileName) {
        if (!this.lastAudioUrl) return false;
        var a = document.createElement('a');
        a.href = this.lastAudioUrl;
        a.download = fileName || 'consultation-voice-backup.webm';
        document.body.appendChild(a);
        a.click();
        document.body.removeChild(a);
        return true;
    },

    _openAudioDb: function () {
        return new Promise(function (resolve, reject) {
            var req = indexedDB.open('MedicoVoiceHistoryDB', 1);
            req.onupgradeneeded = function (e) {
                var db = e.target.result;
                if (!db.objectStoreNames.contains('recordings')) {
                    db.createObjectStore('recordings', { keyPath: 'id' });
                }
            };
            req.onsuccess = function (e) { resolve(e.target.result); };
            req.onerror = function () { reject(req.error); };
        });
    },

    saveAudioToHistory: async function (patientKey, patientName, reason, visitNo, dateTimeText, fileName) {
        if (!this.lastAudioBlob || this.lastAudioBlob.size === 0) return false;
        try {
            var db = await this._openAudioDb();
            var entry = {
                id: 'rec_' + Date.now(),
                patientKey: patientKey || '',
                patientName: patientName || 'Patient',
                reason: reason || 'Consultation',
                visitNo: visitNo || '',
                dateTimeText: dateTimeText || new Date().toLocaleString(),
                fileName: fileName || 'consultation.webm',
                createdAt: Date.now(),
                blob: this.lastAudioBlob
            };
            await new Promise(function (resolve, reject) {
                var tx = db.transaction('recordings', 'readwrite');
                tx.objectStore('recordings').put(entry);
                tx.oncomplete = function () { resolve(true); };
                tx.onerror = function () { reject(tx.error); };
            });
            return true;
        } catch (e) {
            console.warn('saveAudioToHistory failed:', e);
            return false;
        }
    },

    getAudioHistory: async function (patientKey) {
        try {
            var db = await this._openAudioDb();
            var all = await new Promise(function (resolve, reject) {
                var tx = db.transaction('recordings', 'readonly');
                var req = tx.objectStore('recordings').getAll();
                req.onsuccess = function () { resolve(req.result || []); };
                req.onerror = function () { reject(req.error); };
            });
            var filtered = patientKey
                ? all.filter(function (r) { return r.patientKey === patientKey; })
                : all;
            filtered.sort(function (a, b) { return (b.createdAt || 0) - (a.createdAt || 0); });
            return filtered.map(function (r) {
                return {
                    id: r.id,
                    patientName: r.patientName,
                    reason: r.reason,
                    visitNo: r.visitNo,
                    dateTimeText: r.dateTimeText,
                    fileName: r.fileName,
                    audioUrl: r.blob ? URL.createObjectURL(r.blob) : ''
                };
            });
        } catch (e) {
            return [];
        }
    },

    downloadHistoryAudio: async function (id) {
        try {
            var db = await this._openAudioDb();
            var rec = await new Promise(function (resolve, reject) {
                var tx = db.transaction('recordings', 'readonly');
                var req = tx.objectStore('recordings').get(id);
                req.onsuccess = function () { resolve(req.result); };
                req.onerror = function () { reject(req.error); };
            });
            if (!rec || !rec.blob) return false;
            var url = URL.createObjectURL(rec.blob);
            var a = document.createElement('a');
            a.href = url;
            a.download = rec.fileName || 'consultation.webm';
            document.body.appendChild(a);
            a.click();
            document.body.removeChild(a);
            setTimeout(function () { URL.revokeObjectURL(url); }, 2000);
            return true;
        } catch (e) {
            return false;
        }
    },

    stopSpeaking: function () {
        if ('speechSynthesis' in window) {
            window.speechSynthesis.cancel();
        }
    }
};

window.playAlertSound = function (type) {
    try {
        var AudioCtx = window.AudioContext || window.webkitAudioContext;
        if (!AudioCtx) return;
        var ctx = new AudioCtx();
        if (ctx.state === 'suspended') {
            ctx.resume();
        }

        var now = ctx.currentTime;
        var osc = ctx.createOscillator();
        var gain = ctx.createGain();

        if (type === 'wait_30m') {
            // Urgent 30+ min wait alert chime (Double beep high pitch)
            osc.type = 'sine';
            osc.frequency.setValueAtTime(880, now);
            osc.frequency.setValueAtTime(1174.66, now + 0.15);
            gain.gain.setValueAtTime(0.35, now);
            gain.gain.exponentialRampToValueAtTime(0.001, now + 0.5);

            osc.connect(gain);
            gain.connect(ctx.destination);
            osc.start(now);
            osc.stop(now + 0.5);
        } else if (type === 'wait_20m') {
            // 20+ min wait alert chime (Warning tone)
            osc.type = 'sine';
            osc.frequency.setValueAtTime(659.25, now);
            osc.frequency.setValueAtTime(880, now + 0.12);
            gain.gain.setValueAtTime(0.3, now);
            gain.gain.exponentialRampToValueAtTime(0.001, now + 0.45);

            osc.connect(gain);
            gain.connect(ctx.destination);
            osc.start(now);
            osc.stop(now + 0.45);
        } else {
            // New Token / General info chime (Gentle notification ding)
            osc.type = 'sine';
            osc.frequency.setValueAtTime(587.33, now);
            osc.frequency.setValueAtTime(880, now + 0.1);
            gain.gain.setValueAtTime(0.25, now);
            gain.gain.exponentialRampToValueAtTime(0.001, now + 0.35);

            osc.connect(gain);
            gain.connect(ctx.destination);
            osc.start(now);
            osc.stop(now + 0.35);
        }
    } catch (e) {
        console.warn('Could not play alert audio chime:', e);
    }
};

window.MedicoUi = {
    _shortcutHandler: null,
    autoGrowTextareas: function () {
        document.querySelectorAll('.consult-textarea-autogrow').forEach(function (el) {
            el.style.height = 'auto';
            var maxH = el.classList.contains('expanded') ? 460 : 220;
            el.style.height = Math.min(Math.max(el.scrollHeight, 76), maxH) + 'px';
        });
    },
    registerConsultationShortcuts: function (dotNetRef) {
        this.unregisterConsultationShortcuts();
        this._shortcutHandler = function (e) {
            if (e.key !== '/' || e.ctrlKey || e.metaKey || e.altKey) return;
            var tag = (e.target && e.target.tagName) ? e.target.tagName.toUpperCase() : '';
            if (tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT' || (e.target && e.target.isContentEditable)) return;
            e.preventDefault();
            if (dotNetRef) dotNetRef.invokeMethodAsync('OpenPatientSearchFromShortcut');
        };
        document.addEventListener('keydown', this._shortcutHandler);
    },
    unregisterConsultationShortcuts: function () {
        if (this._shortcutHandler) {
            document.removeEventListener('keydown', this._shortcutHandler);
            this._shortcutHandler = null;
        }
    }
};
