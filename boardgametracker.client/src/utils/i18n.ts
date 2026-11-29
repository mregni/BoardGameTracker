import i18n from "i18next";
import LanguageDetector from "i18next-browser-languagedetector";
import Backend from "i18next-http-backend";
import { initReactI18next } from "react-i18next";

const namespaces = [
	"version",
	"game-nights",
	"common",
	"shames",
	"loans",
	"dashboard",
	"expansions",
	"bgg-import",
	"chat",
	"compare",
	"leaderboard",
	"game",
	"games",
	"images",
	"player",
	"error",
	"not-found",
	"location",
	"storage",
	"statistics",
	"sessions",
	"settings",
	"player-session",
	"language",
	"log-levels",
	"badges",
	"rsvp",
	"auth",
] as const;

void i18n
	.use(Backend)
	.use(LanguageDetector)
	.use(initReactI18next)
	.init({
		debug: false,
		supportedLngs: ["en-US", "nl-NL", "nl-BE", "es-ES", "de-DE"],
		fallbackLng: "en-US",
		ns: [...namespaces],
		defaultNS: "common",
		interpolation: {
			escapeValue: false,
		},
		backend: {
			loadPath: (languages: readonly string[]) =>
				import.meta.env.DEV && languages[0] !== "de-DE"
					? "/locales/base/{{ns}}.json"
					: "/locales/{{lng}}/{{ns}}.json",
		},
		react: {
			useSuspense: true,
		},
	});

i18n.services.formatter?.add(
	"capitalize",
	(value: string) => `${value.substring(0, 1).toUpperCase()}${value.substring(1)}`,
);

export default i18n;
