import 'package:material_ui/material_ui.dart';
import 'package:taxi_core/taxi_core.dart';
import 'package:taxi_ui/taxi_ui.dart';

/// What the rider has filled in of a rating. It lives as long as the place of the trip.
final class RatingDraft {
  /// 1 to 5. Zero while the rider has chosen none.
  int stars = 0;

  /// A criterion that is not here was left out.
  final Map<RatingCriterion, bool> marks = {};
  final comment = TextEditingController();

  /// Where the comment stands on the screen.
  final placeOfComment = GlobalKey();

  RateTripBody get body {
    final line = comment.text.trim();
    return RateTripBody(
      stars: stars,
      criteria: [
        for (final MapEntry(:key, :value) in marks.entries)
          CriterionMark(criterion: key, isGood: value),
      ],
      comment: line.isEmpty ? null : line,
    );
  }
}

/// The rating of a completed trip (PLAN-25 section 3.12, F-11): the stars, the four criteria and the comment. The button
/// that sends it stays in sight below the sheet.
class RatingForm extends StatelessWidget {
  const RatingForm(
    this.draft, {
    required this.onChanged,
    required this.isEnabled,
    this.refused,
    super.key,
  });

  final RatingDraft draft;

  /// Something of [draft] is another one now.
  final VoidCallback onChanged;
  final bool isEnabled;

  /// The words of the server about the comment.
  final String? refused;

  @override
  Widget build(BuildContext context) {
    final texts = Texts.of(context);
    void change(VoidCallback write) {
      write();
      onChanged();
    }

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      spacing: Gaps.small,
      children: [
        Semantics(
          header: true,
          child: Text(
            texts.rateTrip,
            style: Theme.of(context).textTheme.titleMedium,
          ),
        ),
        Stars(
          draft.stars,
          onChosen: isEnabled
              ? (stars) => change(() => draft.stars = stars)
              : null,
        ),
        for (final (criterion, name) in [
          (RatingCriterion.safeDriving, texts.safeDriving),
          (RatingCriterion.goodTreatment, texts.goodTreatment),
          (RatingCriterion.cleanVehicle, texts.cleanVehicle),
          (RatingCriterion.punctuality, texts.punctuality),
        ])
          _Criterion(
            name,
            draft.marks[criterion],
            onChosen: isEnabled
                ? (isGood) => change(() {
                    // A second press takes the mark away again.
                    draft.marks[criterion] == isGood
                        ? draft.marks.remove(criterion)
                        : draft.marks[criterion] = isGood;
                  })
                : null,
          ),
        TextField(
          key: draft.placeOfComment,
          controller: draft.comment,
          enabled: isEnabled,
          textInputAction: TextInputAction.done,
          // What a person says about another one stays out of the memory of the keyboard.
          enableIMEPersonalizedLearning: false,
          onChanged: (_) => onChanged(),
          decoration: InputDecoration(
            labelText: texts.comment,
            helperText: texts.commentText,
            errorText: refused,
          ),
        ),
        Text(texts.ratingIsFinal),
      ],
    );
  }
}

/// Five stars of which so many are full. Without [onChosen] they only show a rating.
class Stars extends StatelessWidget {
  const Stars(this.count, {this.onChosen, this.isShownOnly = false, super.key});

  static const _all = 5;

  final int count;
  final ValueChanged<int>? onChosen;

  /// Whether nobody can press them, in any state.
  final bool isShownOnly;

  @override
  Widget build(BuildContext context) {
    final texts = Texts.of(context);
    final color = Theme.of(context).colorScheme.primary;
    IconData signOf(int star) =>
        star <= count ? Icons.star_rounded : Icons.star_outline_rounded;
    if (isShownOnly) {
      return Semantics(
        label: texts.starsOfFive(count),
        child: Row(
          children: [
            for (var star = 1; star <= _all; star++)
              Icon(signOf(star), color: color),
          ],
        ),
      );
    }
    return Row(
      mainAxisAlignment: MainAxisAlignment.spaceEvenly,
      children: [
        for (var star = 1; star <= _all; star++)
          Semantics(
            selected: star == count,
            child: IconButton(
              icon: Icon(signOf(star)),
              color: color,
              tooltip: texts.starsOfFive(star),
              constraints: const BoxConstraints.tightFor(
                width: Sizes.touch,
                height: Sizes.touch,
              ),
              onPressed: switch (onChosen) {
                final choose? => () => choose(star),
                null => null,
              },
            ),
          ),
      ],
    );
  }
}

/// One criterion as good, as not good, or left out.
class _Criterion extends StatelessWidget {
  const _Criterion(this.name, this.isGood, {required this.onChosen});

  final String name;

  /// Null is left out.
  final bool? isGood;
  final ValueChanged<bool>? onChosen;

  @override
  Widget build(BuildContext context) {
    final texts = Texts.of(context);
    return Row(
      children: [
        Expanded(child: Text(name)),
        for (final (answer, sign, full, words) in [
          (
            true,
            Icons.thumb_up_outlined,
            Icons.thumb_up,
            texts.markedGood(name),
          ),
          (
            false,
            Icons.thumb_down_outlined,
            Icons.thumb_down,
            texts.markedBad(name),
          ),
        ])
          IconButton(
            icon: Icon(sign),
            selectedIcon: Icon(full),
            isSelected: isGood == answer,
            tooltip: words,
            constraints: const BoxConstraints.tightFor(
              width: Sizes.touch,
              height: Sizes.touch,
            ),
            onPressed: switch (onChosen) {
              final choose? => () => choose(answer),
              null => null,
            },
          ),
      ],
    );
  }
}
