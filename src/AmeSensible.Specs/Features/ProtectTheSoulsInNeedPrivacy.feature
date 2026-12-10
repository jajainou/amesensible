Feature: Protect the privacy of the Souls In Need
	In order to protect vulnerable people
	As the ÂmeSensible network
	I want the exact position of a Soul In Need to be disclosed only to those who help it

Background:
	Given "Alice" reported a Soul In Need at latitude 48.856614 and longitude 2.352222 needing "Food"

Scenario: Other Sensitive Souls only see a blurred position
	When "Bob" searches Souls In Need within 1000 meters of latitude 48.8566 and longitude 2.3522
	Then 1 Soul In Need is listed
	And "Bob" sees a blurred position of the Soul In Need

Scenario: The reporter sees the exact position
	When "Alice" looks at the Soul In Need
	Then "Alice" sees the exact position of the Soul In Need

Scenario: A Sensitive Soul taking charge of a need sees the exact position
	When "Bob" takes charge of the "Food" need
	Then "Bob" sees the exact position of the Soul In Need

Scenario: A report without activity expires and its exact position is erased
	Given 31 days have passed
	When the inactive reports are expired
	Then the Soul In Need is "Expired"
	And its exact position has been erased
	And "Bob" finds no Soul In Need within 1000 meters of latitude 48.8566 and longitude 2.3522

Scenario: Confirming the presence of a Soul In Need postpones its expiry
	Given 20 days have passed
	And "Bob" confirms the Soul In Need is still there
	And 20 days have passed
	When the inactive reports are expired
	Then the Soul In Need is "Active"
