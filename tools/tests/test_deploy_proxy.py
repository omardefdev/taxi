import json
import re
import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

import deploy_proxy  # noqa: E402


class Answers(unittest.TestCase):
    def test_the_proxy_speaks_with_the_words_of_the_server(self):
        self.assertEqual(deploy_proxy.written(), deploy_proxy.expected())

    def test_another_word_of_the_server_is_another_answer(self):
        source = deploy_proxy.TEXTS.read_text(encoding="utf-8")
        changed = source.replace("Too many requests", "Too many questions")
        self.assertNotEqual(source, changed)
        self.assertNotEqual(deploy_proxy.answers(changed), deploy_proxy.written())

    def test_every_text_of_the_server_is_read(self):
        source = deploy_proxy.TEXTS.read_text(encoding="utf-8")
        self.assertEqual(len(deploy_proxy.texts(source)), source.count("ErrorCode ") - source.count("(ErrorCode "))

    def test_a_document_has_what_the_conventions_ask(self):
        documents = [json.loads(text) for text in re.findall(r"`(\{.*?\})`", deploy_proxy.written())]
        self.assertEqual(len(documents), 8)
        for document in documents:
            self.assertEqual(list(document), ["type", "title", "status", "detail", "code", "traceId"])

    def test_the_language_is_the_first_one_that_the_system_has(self):
        def is_english(wanted):
            return re.search(deploy_proxy.ENGLISH, wanted) is not None

        for wanted in ("en", "EN", "en-GB,en;q=0.9,ar;q=0.8", "fr, en;q=0.7", " en ;q=1", "af,en"):
            self.assertTrue(is_english(wanted), wanted)
        for wanted in ("", "ar", "ar-SY, en;q=0.5", "*", "eng", "fr, ar;q=0.8, en;q=0.7", "fr,  ar, en", "xen", "e, n"):
            self.assertFalse(is_english(wanted), wanted)


if __name__ == "__main__":
    unittest.main()
