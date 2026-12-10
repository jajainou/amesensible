Feature: Report a Soul In Need
	In order to get a Soul In Need helped by the network
	As a Sensitive Soul
	I want to report a Soul In Need I met, with its needs

Scenario: A Sensitive Soul reports a Soul In Need at a new position
	When "Alice" reports a Soul In Need at latitude 3.139003 and longitude 101.686855 needing "Food"
	Then a Soul In Need is created
	And the Soul In Need has an "Open" "Food" need

Scenario: A Soul In Need already reported at the same position is returned instead of a duplicate
	Given "Alice" reported a Soul In Need at latitude 3.139003 and longitude 101.686855 needing "Food"
	When "Bob" reports a Soul In Need at latitude 3.139004 and longitude 101.686854 needing "Clothing"
	Then no Soul In Need is created
	And the Soul In Need already reported is returned

Scenario: A Sensitive Soul confirms a new report despite a Soul In Need nearby
	Given "Alice" reported a Soul In Need at latitude 3.139003 and longitude 101.686855 needing "Food"
	When "Bob" confirms the report of a new Soul In Need at latitude 3.139004 and longitude 101.686854 needing "Clothing"
	Then a Soul In Need is created

Scenario: A Sensitive Soul adds a need to a Soul In Need already reported
	Given "Alice" reported a Soul In Need at latitude 3.139003 and longitude 101.686855 needing "Food"
	When "Bob" adds a "Blanket" need to the Soul In Need
	Then the Soul In Need has an "Open" "Blanket" need

Scenario: A Soul In Need is reported with at least one need
	When "Alice" reports a Soul In Need at latitude 3.139003 and longitude 101.686855 without any need
	Then the request is rejected as invalid

Scenario: An anonymous visitor cannot report a Soul In Need
	When an anonymous visitor reports a Soul In Need at latitude 3.139003 and longitude 101.686855 needing "Food"
	Then the request is rejected as forbidden
