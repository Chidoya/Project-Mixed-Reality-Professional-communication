# Spec Delta

## Purpose

Gives the student the context of a patient file, in nursing terms, before the talk.

## ADDED Requirements

### Requirement: Patient file page
The clipboard SHALL have a Patient page after the Case page with the patient's diagnosis, treatment, course of the
infection, plan, mobility and allergies, in nursing terms.

#### Scenario: Reading the file
- **WHEN** the student turns the clipboard from Case to the next page
- **THEN** the patient file shows the diagnosis cellulitis of the right lower leg and the course of the CRP

### Requirement: Today's status follows the day
The file SHALL show this morning's status of the drawn body state and SHALL NOT name the hidden worry or the person of
the day.

#### Scenario: A day with much pain
- **WHEN** the day has much pain
- **THEN** the file shows pain 7/10 and the extra painkiller, and no word about his worry
